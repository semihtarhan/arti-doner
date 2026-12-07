namespace ArtiDoner.Models;

/// <summary>Menü kategorilerinin ana sayfa ve paneldeki ortak sırası.</summary>
public static class MenuCategories
{
    public static readonly string[] Order =
    [
        "Döner",
        "Menü",
        "Tabak",
        "Çorba",
        "Yan Ürün",
        "İçecek"
    ];

    public static int IndexOf(string category)
    {
        var index = Array.IndexOf(Order, category);
        return index >= 0 ? index : Order.Length;
    }

    public static int Compare(string? left, string? right) =>
        IndexOf(left ?? string.Empty).CompareTo(IndexOf(right ?? string.Empty));
}
