namespace ArtiDoner.Models.Cart;

/// <summary>Sepetteki tek satır. Fiyat burada tutulmaz; her zaman sunucuda DB'den hesaplanır.</summary>
public sealed class CartLine
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public int MenuItemId { get; set; }

    public int Quantity { get; set; } = 1;

    /// <summary>Sipariş anında seçili içerik kimlikleri (varsayılanlar dahil).</summary>
    public List<int> IngredientIds { get; set; } = [];
}
