using System.ComponentModel.DataAnnotations;

namespace ArtiDoner.Models.Entities;

public class MenuItem
{
    public int Id { get; set; }

    [Required]
    [StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(40)]
    public string Category { get; set; } = string.Empty;

    [Range(0, 100000)]
    public decimal BasePrice { get; set; }

    [StringLength(300)]
    public string? Description { get; set; }

    public bool IsAvailable { get; set; } = true;

    public ICollection<MenuItemIngredient> Ingredients { get; set; } = [];
}
