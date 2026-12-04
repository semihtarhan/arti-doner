using ArtiDoner.Models.Cart;

namespace ArtiDoner.Models.ViewModels;

public sealed class CartLineView
{
    public CartLine Source { get; init; } = null!;

    public int MenuItemId { get; init; }

    public string Name { get; init; } = string.Empty;

    public bool IsAvailable { get; init; }

    public int Quantity { get; init; }

    public decimal UnitPrice { get; init; }

    public decimal LineTotal { get; init; }

    public IReadOnlyList<string> Extras { get; init; } = [];

    public IReadOnlyList<string> Removed { get; init; } = [];
}

public sealed class CartView
{
    public IReadOnlyList<CartLineView> Lines { get; init; } = [];

    public decimal Total => Lines.Where(x => x.IsAvailable).Sum(x => x.LineTotal);

    public int Count => Lines.Where(x => x.IsAvailable).Sum(x => x.Quantity);

    public bool HasUnavailable => Lines.Any(x => !x.IsAvailable);

    public bool IsEmpty => Lines.Count == 0;
}
