namespace ArtiDoner.Models.Entities;

/// <summary>
/// Bir ürünün içerik tanımı. IsDefaultIncluded true ise içerikte standart olarak gelir,
/// müşteri sipariş sırasında ekleyip çıkarabilir.
/// </summary>
public class MenuItemIngredient
{
    public int Id { get; set; }

    public int MenuItemId { get; set; }

    public MenuItem MenuItem { get; set; } = null!;

    public int IngredientId { get; set; }

    public Ingredient Ingredient { get; set; } = null!;

    public bool IsDefaultIncluded { get; set; }
}
