using System.Security.Claims;
using ArtiDoner.Data;
using ArtiDoner.Models;
using ArtiDoner.Models.Entities;
using ArtiDoner.Models.Enums;
using ArtiDoner.Models.ViewModels.Admin;
using ArtiDoner.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ArtiDoner.Controllers;

[Authorize(Policy = AdminAuth.Policy)]
public class AdminController(
    DonerDbContext db,
    AdminAuthService adminAuth,
    ILogger<AdminController> logger) : Controller
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Received] = [OrderStatus.Preparing, OrderStatus.Cancelled],
        [OrderStatus.Preparing] = [OrderStatus.ReadyForPickup, OrderStatus.Cancelled],
        [OrderStatus.ReadyForPickup] = [OrderStatus.Delivered, OrderStatus.Cancelled]
    };

    // ---------- Giriş / Çıkış ----------

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction(nameof(Index));
        }

        return View(new AdminLoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("admin-login")]
    public async Task<IActionResult> Login(AdminLoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!adminAuth.Validate(model.Username, model.Password))
        {
            logger.LogWarning("Başarısız esnaf girişi denemesi: {Username}", model.Username);
            ModelState.AddModelError(string.Empty, "Kullanıcı adı veya şifre hatalı.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, adminAuth.DisplayName),
            new(AdminAuth.UsernameClaim, model.Username.Trim().ToLowerInvariant())
        };

        var identity = new ClaimsIdentity(claims, AdminAuth.Scheme);

        await HttpContext.SignInAsync(
            AdminAuth.Scheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = false,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });

        logger.LogInformation("Esnaf girişi yapıldı: {Username}", model.Username);

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(AdminAuth.Scheme);
        return RedirectToAction(nameof(Login));
    }

    // ---------- Panel ----------

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var status = await GetShopStatusAsync(cancellationToken);
        // "Bugün" dükkanın saat dilimine göre (Europe/Istanbul) hesaplanır; sunucu UTC olsa da kaymaz.
        var todayStart = ShopHours.StartOfTodayUtc(ShopHours.UtcNow);

        var orders = await db.PickupOrders
            .AsNoTracking()
            .Include(x => x.Items)
            .Where(x => x.IsEmailVerified && x.Status != OrderStatus.PendingVerification)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        return View(new AdminDashboardViewModel
        {
            DisplayName = adminAuth.DisplayName,
            DonerStatus = status.DonerStatus,
            CrowdStatus = status.CrowdStatus,
            StatusUpdatedAt = status.UpdatedAt,
            PendingCount = orders.Count(x => x.Status == OrderStatus.Received),
            ActiveCount = orders.Count(x =>
                x.Status is OrderStatus.Received or OrderStatus.Preparing or OrderStatus.ReadyForPickup),
            DeliveredToday = orders.Count(x => x.Status == OrderStatus.Delivered && x.CreatedAt >= todayStart),
            RevenueToday = orders
                .Where(x => x.CreatedAt >= todayStart && x.Status != OrderStatus.Cancelled)
                .Sum(x => x.TotalPrice),
            RecentOrders = orders.Take(6).Select(ToRow).ToList()
        });
    }

    // ---------- Bildirimler ----------

    /// <summary>Panelde yeni sipariş bildirimi için hafif sorgu.</summary>
    [HttpGet]
    public async Task<IActionResult> Notifications(CancellationToken cancellationToken)
    {
        var pending = await db.PickupOrders
            .AsNoTracking()
            .Where(x => x.IsEmailVerified && x.Status == OrderStatus.Received)
            .OrderByDescending(x => x.Id)
            .Select(x => new { x.Id, x.OrderCode })
            .ToListAsync(cancellationToken);

        return Json(new
        {
            count = pending.Count,
            latestOrderId = pending.Count == 0 ? 0 : pending[0].Id,
            latestCode = pending.Count == 0 ? null : pending[0].OrderCode
        });
    }

    // ---------- Siparişler ----------

    [HttpGet]
    public async Task<IActionResult> Orders(OrderStatus? status, CancellationToken cancellationToken)
    {
        var query = db.PickupOrders
            .AsNoTracking()
            .Include(x => x.Items)
            .Where(x => x.IsEmailVerified && x.Status != OrderStatus.PendingVerification);

        if (status is not null)
        {
            query = query.Where(x => x.Status == status);
        }

        var orders = await query
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        var todayStart = ShopHours.StartOfTodayUtc(ShopHours.UtcNow);
        var todayOrders = orders
            .Where(x => x.CreatedAt >= todayStart && x.Status != OrderStatus.Cancelled)
            .ToList();

        return View(new AdminOrdersViewModel
        {
            Orders = orders.Select(ToRow).ToList(),
            StatusFilter = status,
            TotalToday = todayOrders.Count,
            RevenueToday = todayOrders.Sum(x => x.TotalPrice)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(
        int id,
        OrderStatus newStatus,
        OrderStatus? status,
        CancellationToken cancellationToken)
    {
        var order = await db.PickupOrders.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (order is null)
        {
            TempData["AdminMessage"] = "Sipariş bulunamadı.";
            TempData["AdminTone"] = "danger";
            return RedirectToAction(nameof(Orders), new { status });
        }

        if (!order.IsEmailVerified || order.Status == OrderStatus.PendingVerification)
        {
            TempData["AdminMessage"] = "Doğrulanmamış siparişin durumu değiştirilemez.";
            TempData["AdminTone"] = "warning";
            return RedirectToAction(nameof(Orders), new { status });
        }

        if (!AllowedTransitions.TryGetValue(order.Status, out var allowed) || !allowed.Contains(newStatus))
        {
            TempData["AdminMessage"] =
                $"{order.OrderCode}: {order.Status.GetDescription()} durumundan {newStatus.GetDescription()} durumuna geçilemez.";
            TempData["AdminTone"] = "warning";
            return RedirectToAction(nameof(Orders), new { status });
        }

        order.Status = newStatus;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Sipariş durumu güncellendi: {OrderCode} -> {Status}", order.OrderCode, newStatus);

        TempData["AdminMessage"] = $"{order.OrderCode} siparişi {newStatus.GetDescription()} olarak güncellendi.";
        TempData["AdminTone"] = "success";
        return RedirectToAction(nameof(Orders), new { status });
    }

    // ---------- Dükkan durumu ----------

    [HttpGet]
    public async Task<IActionResult> Status(CancellationToken cancellationToken)
    {
        var status = await GetShopStatusAsync(cancellationToken);

        return View(new AdminShopStatusViewModel
        {
            DonerStatus = status.DonerStatus,
            CrowdStatus = status.CrowdStatus,
            UpdatedAt = status.UpdatedAt
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(DonerStatus donerStatus, CrowdStatus crowdStatus, CancellationToken cancellationToken)
    {
        var status = await GetShopStatusAsync(cancellationToken);

        status.DonerStatus = donerStatus;
        status.CrowdStatus = crowdStatus;
        status.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        TempData["AdminMessage"] =
            $"Dükkan durumu güncellendi: {donerStatus.GetDescription()} · {crowdStatus.GetDescription()}";
        TempData["AdminTone"] = "success";
        return RedirectToAction(nameof(Status));
    }

    // ---------- Menü ürünleri ----------

    [HttpGet]
    public async Task<IActionResult> MenuItems(CancellationToken cancellationToken)
    {
        var items = await db.MenuItems
            .AsNoTracking()
            .Include(x => x.Ingredients)
            .ToListAsync(cancellationToken);

        var ordered = items
            .OrderBy(x => MenuCategories.IndexOf(x.Category))
            .ThenBy(x => x.Name)
            .Select(x => new AdminMenuItemRow
            {
                Id = x.Id,
                Name = x.Name,
                Category = x.Category,
                BasePrice = x.BasePrice,
                IsAvailable = x.IsAvailable,
                IngredientCount = x.Ingredients.Count
            })
            .ToList();

        return View(new AdminMenuItemsViewModel { Items = ordered });
    }

    [HttpGet]
    public async Task<IActionResult> CreateMenuItem(CancellationToken cancellationToken)
    {
        var model = new MenuItemEditViewModel
        {
            IsAvailable = true,
            Categories = await GetCategoriesAsync(cancellationToken),
            Ingredients = await BuildIngredientChoicesAsync(null, null, cancellationToken)
        };

        return View("MenuItemEdit", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateMenuItem(MenuItemEditViewModel model, CancellationToken cancellationToken)
    {
        if (await db.MenuItems.AnyAsync(x => x.Name == model.Name.Trim(), cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Name), "Bu isimde bir ürün zaten var.");
        }

        if (!ModelState.IsValid)
        {
            model.Categories = await GetCategoriesAsync(cancellationToken);
            model.Ingredients = await RebuildChoicesFromPostedAsync(model.Ingredients, cancellationToken);
            return View("MenuItemEdit", model);
        }

        var item = new MenuItem
        {
            Name = model.Name.Trim(),
            Category = model.Category.Trim(),
            BasePrice = model.BasePrice,
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            IsAvailable = model.IsAvailable
        };

        await ApplyIngredientsAsync(item, model.Ingredients, cancellationToken);

        db.MenuItems.Add(item);
        await db.SaveChangesAsync(cancellationToken);

        TempData["AdminMessage"] = $"{item.Name} menüye eklendi.";
        TempData["AdminTone"] = "success";
        return RedirectToAction(nameof(MenuItems));
    }

    [HttpGet]
    public async Task<IActionResult> EditMenuItem(int id, CancellationToken cancellationToken)
    {
        var item = await db.MenuItems
            .AsNoTracking()
            .Include(x => x.Ingredients)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        var model = new MenuItemEditViewModel
        {
            Id = item.Id,
            Name = item.Name,
            Category = item.Category,
            BasePrice = item.BasePrice,
            Description = item.Description,
            IsAvailable = item.IsAvailable,
            Categories = await GetCategoriesAsync(cancellationToken),
            Ingredients = await BuildIngredientChoicesAsync(
                item.Ingredients.Select(x => x.IngredientId).ToHashSet(),
                item.Ingredients.Where(x => x.IsDefaultIncluded).Select(x => x.IngredientId).ToHashSet(),
                cancellationToken)
        };

        return View("MenuItemEdit", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditMenuItem(int id, MenuItemEditViewModel model, CancellationToken cancellationToken)
    {
        var item = await db.MenuItems
            .Include(x => x.Ingredients)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        if (await db.MenuItems.AnyAsync(x => x.Id != id && x.Name == model.Name.Trim(), cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Name), "Bu isimde başka bir ürün var.");
        }

        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.Categories = await GetCategoriesAsync(cancellationToken);
            model.Ingredients = await RebuildChoicesFromPostedAsync(model.Ingredients, cancellationToken);
            return View("MenuItemEdit", model);
        }

        item.Name = model.Name.Trim();
        item.Category = model.Category.Trim();
        item.BasePrice = model.BasePrice;
        item.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        item.IsAvailable = model.IsAvailable;

        db.MenuItemIngredients.RemoveRange(item.Ingredients);
        item.Ingredients.Clear();

        await ApplyIngredientsAsync(item, model.Ingredients, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        TempData["AdminMessage"] = $"{item.Name} güncellendi.";
        TempData["AdminTone"] = "success";
        return RedirectToAction(nameof(MenuItems));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleMenuItemAvailability(int id, CancellationToken cancellationToken)
    {
        var item = await db.MenuItems.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        item.IsAvailable = !item.IsAvailable;
        await db.SaveChangesAsync(cancellationToken);

        TempData["AdminMessage"] = $"{item.Name} {(item.IsAvailable ? "satışa açıldı" : "satışa kapatıldı")}.";
        TempData["AdminTone"] = item.IsAvailable ? "success" : "warning";
        return RedirectToAction(nameof(MenuItems));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMenuItem(int id, CancellationToken cancellationToken)
    {
        var item = await db.MenuItems.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        db.MenuItems.Remove(item);
        await db.SaveChangesAsync(cancellationToken);

        TempData["AdminMessage"] = $"{item.Name} menüden silindi.";
        TempData["AdminTone"] = "success";
        return RedirectToAction(nameof(MenuItems));
    }

    // ---------- İçerikler ----------

    [HttpGet]
    public async Task<IActionResult> Ingredients(CancellationToken cancellationToken)
    {
        var ingredients = await db.Ingredients
            .AsNoTracking()
            .Include(x => x.MenuItems)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return View(new AdminIngredientsViewModel
        {
            Ingredients = ingredients.Select(x => new AdminIngredientRow
            {
                Id = x.Id,
                Name = x.Name,
                IsAvailable = x.IsAvailable,
                MenuItemCount = x.MenuItems.Count
            }).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateIngredient(AdminIngredientsViewModel model, CancellationToken cancellationToken)
    {
        var name = model.NewName?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["AdminMessage"] = "İçerik adı boş olamaz.";
            TempData["AdminTone"] = "warning";
            return RedirectToAction(nameof(Ingredients));
        }

        if (await db.Ingredients.AnyAsync(x => x.Name == name, cancellationToken))
        {
            TempData["AdminMessage"] = $"{name} zaten var.";
            TempData["AdminTone"] = "warning";
            return RedirectToAction(nameof(Ingredients));
        }

        db.Ingredients.Add(new Ingredient { Name = name });
        await db.SaveChangesAsync(cancellationToken);

        TempData["AdminMessage"] = $"{name} eklendi.";
        TempData["AdminTone"] = "success";
        return RedirectToAction(nameof(Ingredients));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RenameIngredient(int id, string name, CancellationToken cancellationToken)
    {
        var ingredient = await db.Ingredients.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (ingredient is null)
        {
            return NotFound();
        }

        var trimmed = name?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(trimmed))
        {
            TempData["AdminMessage"] = "İçerik adı boş olamaz.";
            TempData["AdminTone"] = "warning";
            return RedirectToAction(nameof(Ingredients));
        }

        if (await db.Ingredients.AnyAsync(x => x.Id != id && x.Name == trimmed, cancellationToken))
        {
            TempData["AdminMessage"] = $"{trimmed} zaten var.";
            TempData["AdminTone"] = "warning";
            return RedirectToAction(nameof(Ingredients));
        }

        ingredient.Name = trimmed;
        await db.SaveChangesAsync(cancellationToken);

        TempData["AdminMessage"] = "İçerik güncellendi.";
        TempData["AdminTone"] = "success";
        return RedirectToAction(nameof(Ingredients));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleIngredient(int id, CancellationToken cancellationToken)
    {
        var ingredient = await db.Ingredients.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (ingredient is null)
        {
            return NotFound();
        }

        ingredient.IsAvailable = !ingredient.IsAvailable;
        await db.SaveChangesAsync(cancellationToken);

        TempData["AdminMessage"] = $"{ingredient.Name} {(ingredient.IsAvailable ? "aktif" : "pasif")} yapıldı.";
        TempData["AdminTone"] = "info";
        return RedirectToAction(nameof(Ingredients));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteIngredient(int id, CancellationToken cancellationToken)
    {
        var ingredient = await db.Ingredients.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (ingredient is null)
        {
            return NotFound();
        }

        db.Ingredients.Remove(ingredient);
        await db.SaveChangesAsync(cancellationToken);

        TempData["AdminMessage"] = $"{ingredient.Name} silindi.";
        TempData["AdminTone"] = "success";
        return RedirectToAction(nameof(Ingredients));
    }

    // ---------- Yardımcılar ----------

    private async Task<ShopStatus> GetShopStatusAsync(CancellationToken cancellationToken)
    {
        var status = await db.ShopStatuses.FirstOrDefaultAsync(cancellationToken);

        if (status is null)
        {
            status = new ShopStatus { Id = 1 };
            db.ShopStatuses.Add(status);
            await db.SaveChangesAsync(cancellationToken);
        }

        return status;
    }

    private Task<List<string>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        db.MenuItems
            .AsNoTracking()
            .Select(x => x.Category)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(cancellationToken);

    private async Task<List<IngredientChoice>> BuildIngredientChoicesAsync(
        IReadOnlySet<int>? included,
        IReadOnlySet<int>? defaults,
        CancellationToken cancellationToken)
    {
        var ingredients = await db.Ingredients
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return ingredients.Select(x => new IngredientChoice
        {
            Id = x.Id,
            Name = x.Name,
            Include = included?.Contains(x.Id) ?? false,
            IsDefault = defaults?.Contains(x.Id) ?? false
        }).ToList();
    }

    private async Task<List<IngredientChoice>> RebuildChoicesFromPostedAsync(
        IEnumerable<IngredientChoice> posted,
        CancellationToken cancellationToken)
    {
        var postedById = posted.ToDictionary(x => x.Id);

        var ingredients = await db.Ingredients
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return ingredients.Select(x =>
        {
            if (!postedById.TryGetValue(x.Id, out var choice))
            {
                return new IngredientChoice { Id = x.Id, Name = x.Name };
            }

            return new IngredientChoice
            {
                Id = x.Id,
                Name = x.Name,
                Include = choice.Include,
                IsDefault = choice.Include && choice.IsDefault
            };
        }).ToList();
    }

    private async Task ApplyIngredientsAsync(
        MenuItem item,
        IEnumerable<IngredientChoice> choices,
        CancellationToken cancellationToken)
    {
        var selected = choices.Where(x => x.Include).ToList();

        if (selected.Count == 0)
        {
            return;
        }

        var selectedIds = selected.Select(x => x.Id).ToList();

        var validIds = await db.Ingredients
            .Where(x => selectedIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        foreach (var choice in selected.Where(x => validIds.Contains(x.Id)))
        {
            item.Ingredients.Add(new MenuItemIngredient
            {
                IngredientId = choice.Id,
                IsDefaultIncluded = choice.IsDefault
            });
        }
    }

    private static AdminOrderRow ToRow(PickupOrder order) => new()
    {
        Id = order.Id,
        OrderCode = order.OrderCode,
        CustomerName = order.CustomerName,
        CustomerEmail = order.CustomerEmail,
        CustomerNote = order.CustomerNote,
        Total = order.TotalPrice,
        CreatedAt = order.CreatedAt,
        Status = order.Status,
        ItemCount = order.Items.Sum(x => x.Quantity),
        TableNumber = order.TableNumber,
        GuestCount = order.GuestCount,
        KvkkAcceptedAt = order.KvkkAcceptedAt,
        KvkkVersion = order.KvkkVersion,
        Items = order.Items
            .Select(x => new AdminOrderItemRow
            {
                Name = x.MenuItemNameSnapshot,
                Quantity = x.Quantity,
                LineTotal = x.LineTotal,
                Summary = x.AddOnsSummarySnapshot
            })
            .ToList()
    };
}
