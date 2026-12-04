using System.ComponentModel.DataAnnotations;

namespace ArtiDoner.Models.Entities;

/// <summary>
/// Ücretsiz içerik kataloğu (patates, domates, turşu, soğan, soslar...).
/// </summary>
public class Ingredient
{
    public int Id { get; set; }

    [Required]
    [StringLength(60)]
    public string Name { get; set; } = string.Empty;

    public bool IsAvailable { get; set; } = true;

    public ICollection<MenuItemIngredient> MenuItems { get; set; } = [];
}
