namespace ArtiDoner.Models.ViewModels;

public sealed class TrackFormViewModel
{
    public string OrderCode { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public string? Error { get; set; }
}

public sealed class TrackResultViewModel
{
    public string OrderCode { get; init; } = string.Empty;

    public string CustomerName { get; init; } = string.Empty;

    public string StatusText { get; init; } = string.Empty;

    public string StatusTone { get; init; } = "info";

    public DateTime CreatedAt { get; init; }

    public decimal Total { get; init; }

    public string? Note { get; init; }

    public int? TableNumber { get; init; }

    public int? GuestCount { get; init; }

    public IReadOnlyList<TrackItemViewModel> Items { get; init; } = [];
}

public sealed class TrackItemViewModel
{
    public string Name { get; init; } = string.Empty;

    public int Quantity { get; init; }

    public decimal LineTotal { get; init; }

    public string Summary { get; init; } = string.Empty;
}
