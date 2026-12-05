using System.ComponentModel.DataAnnotations;

namespace ArtiDoner.Models.ViewModels.Admin;

public sealed class IngredientChoice
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool Include { get; set; }

    public bool IsDefault { get; set; }
}

public sealed class MenuItemEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ürün adı zorunludur.")]
    [StringLength(80, ErrorMessage = "Ürün adı en fazla 80 karakter olabilir.")]
    [Display(Name = "Ürün Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kategori zorunludur.")]
    [StringLength(40, ErrorMessage = "Kategori en fazla 40 karakter olabilir.")]
    [Display(Name = "Kategori")]
    public string Category { get; set; } = string.Empty;

    [Range(0.01, 100000, ErrorMessage = "Fiyat 0'dan büyük olmalıdır.")]
    [Display(Name = "Fiyat (₺)")]
    public decimal BasePrice { get; set; }

    [StringLength(300, ErrorMessage = "Açıklama en fazla 300 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Display(Name = "Satışta")]
    public bool IsAvailable { get; set; } = true;

    public List<IngredientChoice> Ingredients { get; set; } = [];

    public IReadOnlyList<string> Categories { get; set; } = [];
}

public sealed class AdminMenuItemsViewModel
{
    public IReadOnlyList<AdminMenuItemRow> Items { get; init; } = [];
}

public sealed class AdminMenuItemRow
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public decimal BasePrice { get; init; }

    public bool IsAvailable { get; init; }

    public int IngredientCount { get; init; }
}

public sealed class AdminIngredientsViewModel
{
    public IReadOnlyList<AdminIngredientRow> Ingredients { get; init; } = [];

    [Required(ErrorMessage = "İçerik adı zorunludur.")]
    [StringLength(60, ErrorMessage = "İçerik adı en fazla 60 karakter olabilir.")]
    [Display(Name = "Yeni İçerik")]
    public string? NewName { get; set; }
}

public sealed class AdminIngredientRow
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public bool IsAvailable { get; init; }

    public int MenuItemCount { get; init; }
}
