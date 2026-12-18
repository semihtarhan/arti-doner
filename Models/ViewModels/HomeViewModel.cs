namespace ArtiDoner.Models.ViewModels;

public sealed class IngredientOption
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public bool IsDefault { get; init; }
}

public sealed class MenuItemCard
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public decimal BasePrice { get; init; }

    public string? Description { get; init; }

    public IReadOnlyList<IngredientOption> Ingredients { get; init; } = [];
}

public sealed class HomeViewModel
{
    public const string AllCategories = "Tümü";

    public Enums.DonerStatus DonerStatus { get; init; }

    public string DonerStatusImage { get; init; } = "bol.svg";

    /// <summary>Döner tükendiğinde veya çalışma saatleri dışında sipariş alımı kapatılır.</summary>
    public bool OrdersClosed { get; init; }

    public string? ClosedReason { get; init; }

    public bool VerificationEnabled { get; init; } = true;

    public bool IsOpenNow { get; init; } = true;

    public string TodayHours { get; init; } = string.Empty;

    public string? DonerStatusText { get; init; }

    public string DonerStatusTone { get; init; } = "success";

    public string? CrowdStatusText { get; init; }

    public string CrowdStatusTone { get; init; } = "success";

    /// <summary>Yoğunluk görseli: sakin 2, orta 4, çok yoğun 6 silüet.</summary>
    public string CrowdStatusImage { get; init; } = "crowd-sakin.svg";

    public DateTime StatusUpdatedAt { get; init; }

    public IReadOnlyList<(string Category, IReadOnlyList<MenuItemCard> Items)> Categories { get; init; } = [];

    public string? ActiveCategory { get; init; }

    public int CartCount { get; init; }

    public string? Message { get; init; }

    public string? MessageTone { get; init; }
}
