using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using ArtiDoner.Data;
using ArtiDoner.Models;
using ArtiDoner.Models.Enums;
using ArtiDoner.Models.Kvkk;
using ArtiDoner.Models.ViewModels;
using ArtiDoner.Options;
using ArtiDoner.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ArtiDoner.Controllers;

[EnableRateLimiting("order-write")]
public class OrderController(
    DonerDbContext db,
    CartService cart,
    CheckoutDraftStore drafts,
    OrderService orders,
    VerificationCodeService verificationCodes,
    IEmailSender emailSender,
    DevCodeSink devCodes,
    IOptions<SmtpOptions> smtpOptions,
    IOptions<VerificationOptions> verificationOptions,
    ShopStateService shopState,
    IWebHostEnvironment environment,
    ILogger<OrderController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Cart(CancellationToken cancellationToken)
    {
        var view = await orders.BuildCartViewAsync(cart.GetLines(), cancellationToken);
        return View(view);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int menuItemId, int quantity, List<int>? ingredientIds, CancellationToken cancellationToken)
    {
        var item = await db.MenuItems
            .AsNoTracking()
            .Include(x => x.Ingredients)
            .FirstOrDefaultAsync(x => x.Id == menuItemId, cancellationToken);

        var isAjax = IsAjaxRequest();
        var closedReason = (await shopState.GetAsync(cancellationToken)).ClosedReason;

        if (closedReason is not null)
        {
            return isAjax
                ? Json(new { ok = false, message = closedReason })
                : RedirectToHomeWithMessage(closedReason, "warning", "menu");
        }

        if (item is null || !item.IsAvailable)
        {
            return isAjax
                ? Json(new { ok = false, message = "Bu ürün şu anda satışta değil." })
                : RedirectToHomeWithMessage("Bu ürün şu anda satışta değil.", "danger", "menu");
        }

        var allowed = item.Ingredients.Select(x => x.IngredientId).ToHashSet();
        var selected = (ingredientIds ?? []).Where(allowed.Contains).Distinct().ToList();

        if (!cart.TryAdd(item.Id, quantity, selected, out var error))
        {
            return isAjax
                ? Json(new { ok = false, message = error })
                : RedirectToHomeWithMessage(error ?? "Ürün sepete eklenemedi.", "warning", "menu");
        }

        if (isAjax)
        {
            return Json(new
            {
                ok = true,
                message = $"{item.Name} sepetinize eklendi.",
                cartCount = cart.Count
            });
        }

        return RedirectToHomeWithMessage($"{item.Name} sepete eklendi.", "success", "menu");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(Guid lineId, int quantity, CancellationToken cancellationToken)
    {
        cart.UpdateQuantity(lineId, quantity);
        var view = await orders.BuildCartViewAsync(cart.GetLines(), cancellationToken);

        if (IsAjaxRequest())
        {
            var line = view.Lines.FirstOrDefault(x => x.Source.Id == lineId);

            return Json(new
            {
                ok = true,
                removed = line is null,
                quantity = line?.Quantity ?? 0,
                lineTotal = line?.LineTotal ?? 0m,
                total = view.Total,
                count = view.Count,
                hasUnavailable = view.HasUnavailable
            });
        }

        return RedirectToAction(nameof(Cart));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(Guid lineId)
    {
        cart.Remove(lineId);

        if (IsAjaxRequest())
        {
            return Json(new { ok = true, count = cart.Count });
        }

        TempData["Message"] = "Ürün sepetten çıkarıldı.";
        TempData["MessageTone"] = "info";
        return RedirectToAction(nameof(Cart));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ClearCart()
    {
        cart.ClearAll();

        if (IsAjaxRequest())
        {
            return Json(new { ok = true, count = 0 });
        }

        TempData["Message"] = "Sepet temizlendi.";
        TempData["MessageTone"] = "info";
        return RedirectToAction(nameof(Cart));
    }

    [HttpGet]
    public async Task<IActionResult> Checkout(CancellationToken cancellationToken)
    {
        var closedReason = (await shopState.GetAsync(cancellationToken)).ClosedReason;

        if (closedReason is not null)
        {
            TempData["Message"] = closedReason;
            TempData["MessageTone"] = "warning";
            return RedirectToAction(nameof(HomeController.Index), "Home", null, "menu");
        }

        var lines = cart.GetLines();

        if (lines.Count == 0)
        {
            TempData["Message"] = "Sipariş vermek için önce sepetinize ürün ekleyin.";
            TempData["MessageTone"] = "info";
            return RedirectToAction(nameof(HomeController.Index), "Home", null, "menu");
        }

        return View(await BuildCheckoutViewModelAsync(new CheckoutViewModel(), cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel model, CancellationToken cancellationToken)
    {
        var closedReason = (await shopState.GetAsync(cancellationToken)).ClosedReason;

        if (closedReason is not null)
        {
            TempData["Message"] = closedReason;
            TempData["MessageTone"] = "warning";
            return RedirectToAction(nameof(HomeController.Index), "Home", null, "menu");
        }

        var lines = cart.GetLines();
        await PopulateCheckoutMetaAsync(model, cancellationToken);

        if (model.Cart.IsEmpty)
        {
            TempData["Message"] = "Sepetiniz boş.";
            TempData["MessageTone"] = "info";
            return RedirectToAction(nameof(HomeController.Index), "Home", null, "menu");
        }

        if (model.Cart.HasUnavailable)
        {
            ModelState.AddModelError(string.Empty, "Sepetinizde artık satışta olmayan ürün var. Lütfen sepeti güncelleyin.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        int? tableNumber = null;
        int? guestCount = null;

        if (model.WantsTable)
        {
            if (model.TableNumber is null)
            {
                ModelState.AddModelError(nameof(model.TableNumber), "Krokiden bir masa seçin.");
            }
            else if (!DiningTables.IsValid(model.TableNumber.Value))
            {
                ModelState.AddModelError(nameof(model.TableNumber), "Seçilen masa bulunamadı.");
            }
            else if (model.OccupiedTables.Contains(model.TableNumber.Value))
            {
                ModelState.AddModelError(nameof(model.TableNumber), "Bu masa şu anda dolu, başka bir masa seçin.");
            }

            if (model.GuestCount is null)
            {
                ModelState.AddModelError(nameof(model.GuestCount), "Kişi sayısını seçin.");
            }

            if (!model.ReservationAllowed)
            {
                ModelState.AddModelError(string.Empty,
                    $"Şu anda masa rezervasyonu alınamıyor. Bugünkü çalışma saatlerimiz {model.TodayHours}.");
            }

            if (ModelState.IsValid)
            {
                tableNumber = model.TableNumber;
                guestCount = model.GuestCount;
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Sipariş burada oluşturulmaz: önce KVKK metninin tamamı okunup onaylanmalıdır.
        drafts.Save(new CheckoutDraft
        {
            CustomerName = model.CustomerName.Trim(),
            CustomerEmail = model.CustomerEmail.Trim().ToLowerInvariant(),
            CustomerNote = string.IsNullOrWhiteSpace(model.CustomerNote) ? null : model.CustomerNote.Trim(),
            TableNumber = tableNumber,
            GuestCount = guestCount
        });

        return RedirectToAction(nameof(Consent));
    }

    [HttpGet]
    public async Task<IActionResult> Consent(CancellationToken cancellationToken)
    {
        var draft = drafts.Get();

        if (draft is null)
        {
            TempData["Message"] = "Onay adımının süresi doldu. Lütfen sipariş bilgilerinizi tekrar girin.";
            TempData["MessageTone"] = "warning";
            return RedirectToAction(nameof(Checkout));
        }

        var lines = cart.GetLines();

        if (lines.Count == 0)
        {
            drafts.Clear();
            TempData["Message"] = "Sepetiniz boş.";
            TempData["MessageTone"] = "info";
            return RedirectToAction(nameof(HomeController.Index), "Home", null, "menu");
        }

        return View(await BuildConsentViewModelAsync(draft, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Consent(ConsentViewModel model, CancellationToken cancellationToken)
    {
        var draft = drafts.Get();

        if (draft is null)
        {
            TempData["Message"] = "Onay adımının süresi doldu. Lütfen sipariş bilgilerinizi tekrar girin.";
            TempData["MessageTone"] = "warning";
            return RedirectToAction(nameof(Checkout));
        }

        var closedReason = (await shopState.GetAsync(cancellationToken)).ClosedReason;

        if (closedReason is not null)
        {
            TempData["Message"] = closedReason;
            TempData["MessageTone"] = "warning";
            return RedirectToAction(nameof(HomeController.Index), "Home", null, "menu");
        }

        if (!string.Equals(model.ReadToEnd, "1", StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(ConsentViewModel.ReadToEnd),
                "Onay verebilmek için metni sonuna kadar okumanız gerekir.");
        }

        if (!model.Accepted)
        {
            ModelState.AddModelError(nameof(ConsentViewModel.Accepted),
                "Devam etmek için KVKK metnini okuyup onaylamanız gerekir.");
        }

        if (!ModelState.IsValid)
        {
            var invalid = await BuildConsentViewModelAsync(draft, cancellationToken);
            invalid.Accepted = model.Accepted;
            invalid.ReadToEnd = model.ReadToEnd;
            return View(invalid);
        }

        var lines = cart.GetLines();

        if (lines.Count == 0)
        {
            drafts.Clear();
            TempData["Message"] = "Sepetiniz boş.";
            TempData["MessageTone"] = "info";
            return RedirectToAction(nameof(HomeController.Index), "Home", null, "menu");
        }

        var consent = new KvkkConsent(
            DateTime.UtcNow,
            KvkkText.Version,
            HashIpForConsent(HttpContext.Connection.RemoteIpAddress?.ToString()));

        CreatedOrder created;

        try
        {
            created = await orders.CreateOrderAsync(
                lines,
                draft.CustomerName,
                draft.CustomerEmail,
                draft.CustomerNote,
                draft.TableNumber,
                draft.GuestCount,
                consent,
                cancellationToken);
        }
        catch (OrderValidationException ex)
        {
            var failed = await BuildConsentViewModelAsync(draft, cancellationToken);
            failed.Error = ex.Message;
            return View(failed);
        }

        drafts.Clear();
        cart.Clear();

        if (!verificationOptions.Value.Enabled)
        {
            // E-posta doğrulama kapalı: sipariş zaten "Alındı" durumunda oluşturuldu.
            return RedirectToAction(nameof(Success), new { orderCode = created.Order.OrderCode });
        }

        await TrySendVerificationEmailAsync(created.Order, created.PlainCode!, cancellationToken);

        return RedirectToAction(nameof(Verify), new { orderCode = created.Order.OrderCode });
    }



    [HttpGet]
    public async Task<IActionResult> Verify(string orderCode, CancellationToken cancellationToken)
    {
        var order = await orders.GetByCodeAsync(orderCode, cancellationToken);

        if (order is null)
        {
            return RedirectToHomeWithMessage("Sipariş bulunamadı. Lütfen sipariş kodunuzu kontrol edin.", "danger");
        }

        if (order.IsEmailVerified || !verificationOptions.Value.Enabled)
        {
            return RedirectToAction(nameof(Success), new { orderCode = order.OrderCode });
        }

        var model = await BuildVerifyViewModelAsync(order, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("verify-code")]
    public async Task<IActionResult> Verify(VerifyViewModel model, CancellationToken cancellationToken)
    {
        var order = await orders.GetByCodeAsync(model.OrderCode, cancellationToken);

        if (order is null)
        {
            return RedirectToHomeWithMessage("Sipariş bulunamadı.", "danger");
        }

        if (order.IsEmailVerified || !verificationOptions.Value.Enabled)
        {
            return RedirectToAction(nameof(Success), new { orderCode = order.OrderCode });
        }

        if (!ModelState.IsValid)
        {
            var invalidModel = await BuildVerifyViewModelAsync(order, cancellationToken);
            invalidModel.Code = model.Code;
            return View(invalidModel);
        }

        var result = await verificationCodes.VerifyAsync(order, model.Code, cancellationToken);

        if (result.Outcome == VerifyOutcome.Success)
        {
            return RedirectToAction(nameof(Success), new { orderCode = order.OrderCode });
        }

        var failedModel = await BuildVerifyViewModelAsync(order, cancellationToken);
        failedModel.Code = model.Code;
        ModelState.AddModelError(nameof(VerifyViewModel.Code), result.Message);
        return View(failedModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("verify-code")]
    public async Task<IActionResult> Resend(string orderCode, CancellationToken cancellationToken)
    {
        var order = await orders.GetByCodeAsync(orderCode, cancellationToken);

        if (order is null)
        {
            return RedirectToHomeWithMessage("Sipariş bulunamadı.", "danger");
        }

        if (order.IsEmailVerified || !verificationOptions.Value.Enabled)
        {
            return RedirectToAction(nameof(Success), new { orderCode = order.OrderCode });
        }

        if (!await verificationCodes.CanResendAsync(order, cancellationToken))
        {
            TempData["Message"] = "Yeni kod istemek için biraz bekleyin veya saatlik limite ulaştınız.";
            TempData["MessageTone"] = "warning";
            return RedirectToAction(nameof(Verify), new { orderCode = order.OrderCode });
        }

        var plainCode = await verificationCodes.IssueAsync(order, cancellationToken);
        await TrySendVerificationEmailAsync(order, plainCode, cancellationToken);

        TempData["Message"] = "Yeni doğrulama kodu gönderildi.";
        TempData["MessageTone"] = "success";
        return RedirectToAction(nameof(Verify), new { orderCode = order.OrderCode });
    }

    [HttpGet]
    public async Task<IActionResult> Success(string orderCode, CancellationToken cancellationToken)
    {
        var order = await orders.GetByCodeAsync(orderCode, cancellationToken);

        if (order is null)
        {
            return RedirectToHomeWithMessage("Sipariş bulunamadı.", "danger");
        }

        if (!order.IsEmailVerified)
        {
            return RedirectToAction(nameof(Verify), new { orderCode = order.OrderCode });
        }

        return View(order);
    }

    [HttpGet]
    public IActionResult Track() => View(new TrackFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Track(TrackFormViewModel model, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(model.OrderCode) || string.IsNullOrWhiteSpace(model.CustomerEmail))
        {
            model.Error = "Sipariş kodu ve e-posta zorunludur.";
            return View(model);
        }

        var order = await orders.GetByCodeAndEmailAsync(model.OrderCode, model.CustomerEmail, cancellationToken);

        if (order is null)
        {
            model.Error = "Bu kod ve e-posta ile eşleşen sipariş bulunamadı.";
            return View(model);
        }

        if (order.Status == OrderStatus.PendingVerification)
        {
            model.Error = "Bu sipariş henüz doğrulanmamış. Lütfen e-postanıza gelen kodu girin.";
            return View(model);
        }

        return View("TrackResult", new TrackResultViewModel
        {
            OrderCode = order.OrderCode,
            CustomerName = order.CustomerName,
            StatusText = order.Status.GetDescription(),
            StatusTone = order.Status.Tone(),
            CreatedAt = order.CreatedAt,
            Total = order.TotalPrice,
            Note = order.CustomerNote,
            TableNumber = order.TableNumber,
            GuestCount = order.GuestCount,
            Items = order.Items
                .Select(x => new TrackItemViewModel
                {
                    Name = x.MenuItemNameSnapshot,
                    Quantity = x.Quantity,
                    LineTotal = x.LineTotal,
                    Summary = x.AddOnsSummarySnapshot
                })
                .ToList()
        });
    }

    private async Task<VerifyViewModel> BuildVerifyViewModelAsync(Models.Entities.PickupOrder order, CancellationToken cancellationToken)
    {
        var snapshot = await verificationCodes.GetSnapshotAsync(order.Id, cancellationToken);
        var smtpConfigured = !string.IsNullOrWhiteSpace(smtpOptions.Value.Host);

        return new VerifyViewModel
        {
            OrderCode = order.OrderCode,
            MaskedEmail = OrderService.MaskEmail(order.CustomerEmail),
            CustomerName = order.CustomerName,
            ItemCount = order.Items.Sum(x => x.Quantity),
            Total = order.TotalPrice,
            RemainingAttempts = snapshot.RemainingAttempts,
            SecondsUntilResend = snapshot.SecondsUntilResend,
            Expired = snapshot.Expired,
            DevCode = environment.IsDevelopment() && !smtpConfigured
                ? devCodes.TryGet(order.OrderCode)
                : null
        };
    }

    private async Task TrySendVerificationEmailAsync(
        Models.Entities.PickupOrder order,
        string plainCode,
        CancellationToken cancellationToken)
    {
        var smtpConfigured = !string.IsNullOrWhiteSpace(smtpOptions.Value.Host);

        if (environment.IsDevelopment() && !smtpConfigured)
        {
            devCodes.Set(order.OrderCode, plainCode);
        }

        var (subject, html, text) = BuildVerificationEmail(order, plainCode);

        try
        {
            await emailSender.SendAsync(order.CustomerEmail, subject, html, text, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Doğrulama e-postası gönderilemedi: {OrderCode}", order.OrderCode);

            TempData["Message"] = "E-posta gönderilemedi. Doğrulama ekranından yeniden göndermeyi deneyin.";
            TempData["MessageTone"] = "warning";
        }
    }

    private static (string Subject, string Html, string Text) BuildVerificationEmail(
        Models.Entities.PickupOrder order,
        string code)
    {
        var subject = $"Artı Döner sipariş doğrulama kodunuz: {code}";

        // Kullanıcıdan gelen metinler e-postaya HTML olarak gömülüyor; kaçış yapılmazsa
        // isim/ürün adı üzerinden e-posta içeriği bozulabilir.
        var safeName = HtmlEncoder.Default.Encode(order.CustomerName);
        var safeOrderCode = HtmlEncoder.Default.Encode(order.OrderCode);

        var itemLines = string.Join(
            Environment.NewLine,
            order.Items.Select(x => $"- {x.Quantity} x {x.MenuItemNameSnapshot} ({x.LineTotal:0.##} TL)"));

        var text = $"""
            Merhaba {order.CustomerName},

            Artı Döner'den verdiğiniz gel-al siparişini doğrulamak için kodunuz: {code}

            Bu kod {order.OrderCode} numaralı sipariş için geçerlidir ve 10 dakika içinde kullanılmalıdır.

            Sipariş özeti:
            {itemLines}

            Toplam: {order.TotalPrice:0.##} TL
            {(order.TableNumber is not null ? $"Masa: {order.TableNumber} · {order.GuestCount} kişi" : "Teslim: Gel-Al")}

            Bu siparişi siz vermediyseniz bu e-postayı yok sayabilirsiniz.
            """;

        var rows = string.Join("", order.Items.Select(x =>
            $"<tr><td style=\"padding:6px 0;\">{x.Quantity} x {HtmlEncoder.Default.Encode(x.MenuItemNameSnapshot)}</td>" +
            $"<td style=\"padding:6px 0;text-align:right;\">{x.LineTotal:0.##} TL</td></tr>"));

        var html = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;background:#fdf7ef;padding:24px;color:#2c1810;">
              <div style="max-width:520px;margin:0 auto;background:#ffffff;border-radius:16px;padding:28px;border:1px solid #f0dfc8;">
                <h1 style="margin:0 0 4px;font-size:22px;color:#a11d1d;">Artı Döner</h1>
                <p style="margin:0 0 20px;color:#7b5b45;">Gel-Al sipariş doğrulaması</p>
                <p>Merhaba <strong>{safeName}</strong>,</p>
                <p>Siparişinizi doğrulamak için aşağıdaki 6 haneli kodu girin:</p>
                <div style="font-size:34px;letter-spacing:10px;font-weight:700;text-align:center;background:#fdf3e4;border-radius:12px;padding:16px;margin:20px 0;color:#5c3a21;">{code}</div>
                <p style="color:#7b5b45;">Kod 10 dakika geçerlidir. Sipariş kodu: <strong>{safeOrderCode}</strong></p>
                <table style="width:100%;border-collapse:collapse;margin-top:18px;border-top:1px solid #f0dfc8;">
                  {rows}
                  <tr><td style="padding:10px 0 0;font-weight:700;">Toplam</td><td style="padding:10px 0 0;text-align:right;font-weight:700;">{order.TotalPrice:0.##} TL</td></tr>
                </table>
                <p style="margin:14px 0 0;color:#7b5b45;font-size:14px;">{(order.TableNumber is not null ? $"Masa {order.TableNumber} · {order.GuestCount} kişi" : "Gel-Al teslim")}</p>
                <p style="margin-top:22px;font-size:13px;color:#9a7b64;">Bu siparişi siz vermediyseniz bu e-postayı yok sayabilirsiniz.</p>
              </div>
            </div>
            """;

        return (subject, html, text);
    }

    private async Task<ConsentViewModel> BuildConsentViewModelAsync(
        CheckoutDraft draft,
        CancellationToken cancellationToken) => new()
    {
        CustomerName = draft.CustomerName,
        CustomerEmail = draft.CustomerEmail,
        CustomerNote = draft.CustomerNote,
        TableNumber = draft.TableNumber,
        GuestCount = draft.GuestCount,
        Cart = await orders.BuildCartViewAsync(cart.GetLines(), cancellationToken),
        TextVersion = KvkkText.Version,
        RetentionDays = KvkkText.PersonalDataRetentionDays,
        VerificationEnabled = verificationOptions.Value.Enabled
    };

    /// <summary>Onay kanıtı için IP adresini pepper anahtarıyla geri döndürülemez şekilde özetler.</summary>
    private string HashIpForConsent(string? ipAddress)
    {
        var pepper = verificationOptions.Value.Pepper;

        if (string.IsNullOrWhiteSpace(pepper))
        {
            pepper = "artidoner-kvkk";
        }

        var data = Encoding.UTF8.GetBytes(ipAddress ?? "unknown");
        var key = Encoding.UTF8.GetBytes(pepper);

        return Convert.ToHexString(HMACSHA256.HashData(key, data)).ToLowerInvariant();
    }

    private bool IsAjaxRequest() =>
        string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

    private async Task<CheckoutViewModel> BuildCheckoutViewModelAsync(
        CheckoutViewModel model,
        CancellationToken cancellationToken)
    {
        await PopulateCheckoutMetaAsync(model, cancellationToken);
        return model;
    }

    private async Task PopulateCheckoutMetaAsync(CheckoutViewModel model, CancellationToken cancellationToken)
    {
        var now = ShopHours.UtcNow;
        var state = await shopState.GetAsync(cancellationToken);

        model.Cart = await orders.BuildCartViewAsync(cart.GetLines(), cancellationToken);
        model.OccupiedTables = await orders.GetOccupiedTablesAsync(now, cancellationToken);
        model.ReservationAllowed = state.ReservationsAllowed;
        model.IsOpenNow = state.IsOpenNow;
        model.HoursEnforced = state.HoursEnforced;
        model.TodayHours = ShopHours.TodayHoursText(now);
        model.VerificationEnabled = verificationOptions.Value.Enabled;
    }

    private IActionResult RedirectToHomeWithMessage(string message, string tone, string? fragment = null)
    {
        TempData["Message"] = message;
        TempData["MessageTone"] = tone;
        return RedirectToAction(nameof(HomeController.Index), "Home", null, fragment);
    }
}
