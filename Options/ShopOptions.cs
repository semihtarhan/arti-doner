namespace ArtiDoner.Options;

public class ShopOptions
{
    public const string SectionName = "Shop";

    /// <summary>
    /// true: çalışma saatleri dışında sipariş alınmaz.
    /// Geliştirme/test sırasında appsettings.Development.json içinde false yapılabilir.
    /// </summary>
    public bool EnforceHours { get; set; } = true;
}
