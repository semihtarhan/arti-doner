using ArtiDoner.Data;
using ArtiDoner.Models.Cart;
using ArtiDoner.Models.Entities;
using ArtiDoner.Models.Enums;
using ArtiDoner.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ArtiDoner.Services;

public sealed class OrderValidationException(string message) : Exception(message);

public sealed record CreatedOrder(PickupOrder Order, string PlainCode);

public sealed class OrderService(
    DonerDbContext db,
    VerificationCodeService verificationCodes,
    ILogger<OrderService> logger)
{
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    /// <summary>Sepeti veritabanındaki güncel ürün ve içeriklerle eşleştirir; fiyatı sunucuda hesaplar.</summary>
    public async Task<CartView> BuildCartViewAsync(IReadOnlyList<CartLine> lines, CancellationToken cancellationToken = default)
    {
        if (lines.Count == 0)
        {
            return new CartView();
        }

        var ids = lines.Select(x => x.MenuItemId).Distinct().ToList();

        var items = await db.MenuItems
            .AsNoTracking()
            .Include(x => x.Ingredients)
            .ThenInclude(x => x.Ingredient)
            .Where(x => ids.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        var views = new List<CartLineView>(lines.Count);

        foreach (var line in lines)
        {
            if (!items.TryGetValue(line.MenuItemId, out var item))
            {
                views.Add(new CartLineView
                {
                    Source = line,
                    MenuItemId = line.MenuItemId,
                    Name = "Kaldırılmış ürün",
                    IsAvailable = false,
                    Quantity = line.Quantity
                });
                continue;
            }

            var (extras, removed) = DescribeIngredients(item, line.IngredientIds);
            var quantity = Math.Clamp(line.Quantity, 1, 10);

            views.Add(new CartLineView
            {
                Source = line,
                MenuItemId = item.Id,
                Name = item.Name,
                IsAvailable = item.IsAvailable,
                Quantity = quantity,
                UnitPrice = item.BasePrice,
                LineTotal = item.BasePrice * quantity,
                Extras = extras,
                Removed = removed
            });
        }

        return new CartView { Lines = views };
    }

    public async Task<CreatedOrder> CreateOrderAsync(
        IReadOnlyList<CartLine> lines,
        string customerName,
        string customerEmail,
        string? customerNote,
        CancellationToken cancellationToken = default)
    {
        if (lines.Count == 0)
        {
            throw new OrderValidationException("Sepetiniz boş.");
        }

        var cartView = await BuildCartViewAsync(lines, cancellationToken);

        if (cartView.HasUnavailable)
        {
            throw new OrderValidationException("Sepetinizde artık satışta olmayan ürün var. Lütfen sepeti güncelleyin.");
        }

        if (cartView.IsEmpty || cartView.Total <= 0)
        {
            throw new OrderValidationException("Sipariş toplamı hesaplanamadı. Lütfen sepeti kontrol edin.");
        }

        var order = new PickupOrder
        {
            OrderCode = await GenerateOrderCodeAsync(cancellationToken),
            CustomerName = customerName.Trim(),
            CustomerEmail = customerEmail.Trim().ToLowerInvariant(),
            OrderType = OrderType.Pickup,
            CustomerNote = string.IsNullOrWhiteSpace(customerNote) ? null : customerNote.Trim(),
            TotalPrice = cartView.Total,
            Status = OrderStatus.PendingVerification,
            IsEmailVerified = false,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var line in cartView.Lines)
        {
            order.Items.Add(new PickupOrderItem
            {
                MenuItemId = line.MenuItemId,
                MenuItemNameSnapshot = line.Name,
                AddOnsSummarySnapshot = BuildSnapshot(line.Extras, line.Removed),
                Quantity = line.Quantity,
                LineTotal = line.LineTotal
            });
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        db.PickupOrders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        var code = await verificationCodes.IssueAsync(order, cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Yeni sipariş oluşturuldu: {OrderCode}, {Total} TL, {Email}",
            order.OrderCode,
            order.TotalPrice,
            order.CustomerEmail);

        return new CreatedOrder(order, code);
    }

    public Task<PickupOrder?> GetByCodeAsync(string orderCode, CancellationToken cancellationToken = default)
    {
        return db.PickupOrders
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.OrderCode == orderCode, cancellationToken);
    }

    public Task<PickupOrder?> GetByCodeAndEmailAsync(
        string orderCode,
        string email,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();

        return db.PickupOrders
            .Include(x => x.Items)
            .FirstOrDefaultAsync(
                x => x.OrderCode == orderCode && x.CustomerEmail == normalizedEmail,
                cancellationToken);
    }

    public static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');

        if (at <= 0)
        {
            return "***";
        }

        var name = email[..at];
        var domain = email[(at + 1)..];
        var visible = name.Length <= 2 ? 1 : 2;

        return $"{name[..visible]}***@{domain}";
    }

    private (IReadOnlyList<string> Extras, IReadOnlyList<string> Removed) DescribeIngredients(
        MenuItem item,
        IReadOnlyCollection<int> selectedIds)
    {
        var allowed = item.Ingredients
            .OrderBy(x => x.Ingredient.Name)
            .ToList();

        if (allowed.Count == 0)
        {
            return ([], []);
        }

        var selected = selectedIds.ToHashSet();

        var extras = allowed
            .Where(x => !x.IsDefaultIncluded && selected.Contains(x.IngredientId))
            .Select(x => x.Ingredient.Name)
            .ToList();

        var removed = allowed
            .Where(x => x.IsDefaultIncluded && !selected.Contains(x.IngredientId))
            .Select(x => x.Ingredient.Name)
            .ToList();

        return (extras, removed);
    }

    private static string BuildSnapshot(IReadOnlyList<string> extras, IReadOnlyList<string> removed)
    {
        var parts = new List<string>();

        if (extras.Count > 0)
        {
            parts.Add($"Ekstra: {string.Join(", ", extras)}");
        }

        if (removed.Count > 0)
        {
            parts.Add($"Çıkarıldı: {string.Join(", ", removed)}");
        }

        var summary = string.Join(" | ", parts);
        return summary.Length > 300 ? summary[..300] : summary;
    }

    private async Task<string> GenerateOrderCodeAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var suffix = new string(Enumerable.Range(0, 5)
                .Select(_ => CodeAlphabet[Random.Shared.Next(CodeAlphabet.Length)])
                .ToArray());

            var code = $"AD-{suffix}";

            if (!await db.PickupOrders.AnyAsync(x => x.OrderCode == code, cancellationToken))
            {
                return code;
            }
        }

        throw new InvalidOperationException("Benzersiz sipariş kodu üretilemedi.");
    }
}
