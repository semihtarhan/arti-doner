using System.Text.Json;
using ArtiDoner.Models.Cart;

namespace ArtiDoner.Services;

public sealed class CartService(IHttpContextAccessor httpContextAccessor)
{
    private const string SessionKey = "artidoner.cart.v1";
    private const int MaxLines = 20;
    private const int MaxQuantityPerLine = 10;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public IReadOnlyList<CartLine> GetLines()
    {
        var session = httpContextAccessor.HttpContext?.Session;
        var json = session?.GetString(SessionKey);

        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<CartLine>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public int Count => GetLines().Sum(x => x.Quantity);

    public int DistinctLineCount => GetLines().Count;

    public bool TryAdd(int menuItemId, int quantity, IEnumerable<int> ingredientIds, out string? error)
    {
        error = null;
        quantity = Math.Clamp(quantity, 1, MaxQuantityPerLine);

        var lines = GetLines().ToList();
        var normalizedIngredients = ingredientIds.Distinct().Order().ToList();

        var existing = lines.FirstOrDefault(x =>
            x.MenuItemId == menuItemId &&
            x.IngredientIds.Order().SequenceEqual(normalizedIngredients));

        if (existing is not null)
        {
            existing.Quantity = Math.Min(existing.Quantity + quantity, MaxQuantityPerLine);
        }
        else
        {
            if (lines.Count >= MaxLines)
            {
                error = "Sepet en fazla 20 farklı ürün satırı alabilir.";
                return false;
            }

            lines.Add(new CartLine
            {
                MenuItemId = menuItemId,
                Quantity = quantity,
                IngredientIds = normalizedIngredients
            });
        }

        Save(lines);
        return true;
    }

    public bool UpdateQuantity(Guid lineId, int quantity)
    {
        var lines = GetLines().ToList();
        var line = lines.FirstOrDefault(x => x.Id == lineId);

        if (line is null)
        {
            return false;
        }

        // Adet en az 1 kalır; ürünü kaldırmak için "Çıkar" kullanılır.
        line.Quantity = Math.Clamp(quantity, 1, MaxQuantityPerLine);

        Save(lines);
        return true;
    }

    public bool ClearAll()
    {
        var hadItems = GetLines().Count > 0;
        Clear();
        return hadItems;
    }

    public bool Remove(Guid lineId)
    {
        var lines = GetLines().ToList();
        var removed = lines.RemoveAll(x => x.Id == lineId) > 0;

        if (removed)
        {
            Save(lines);
        }

        return removed;
    }

    public void Clear()
    {
        httpContextAccessor.HttpContext?.Session.Remove(SessionKey);
    }

    private void Save(IReadOnlyList<CartLine> lines)
    {
        var session = httpContextAccessor.HttpContext?.Session;

        if (session is null)
        {
            return;
        }

        if (lines.Count == 0)
        {
            session.Remove(SessionKey);
            return;
        }

        session.SetString(SessionKey, JsonSerializer.Serialize(lines, JsonOptions));
    }
}
