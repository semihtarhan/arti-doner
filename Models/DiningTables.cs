namespace ArtiDoner.Models;

/// <summary>Dükkanın masa krokisi. Koordinatlar kroki görselinin yüzdesidir.</summary>
public static class DiningTables
{
    public static readonly IReadOnlyList<DiningTable> All =
    [
        new(1, 71.5, 3.0),
        new(2, 92.4, 12.0),
        new(3, 93.1, 23.1),
        new(4, 93.1, 35.0),
        new(5, 11.1, 52.8),
        new(6, 38.8, 52.8),
        new(7, 11.4, 63.7),
        new(8, 38.8, 63.6),
        new(9, 89.1, 54.0),
        new(10, 24.5, 96.4),
        new(11, 78.4, 96.3)
    ];

    public static int Max => All.Count;

    public static bool IsValid(int tableNumber) => All.Any(x => x.Number == tableNumber);
}

public sealed record DiningTable(int Number, double XPercent, double YPercent);
