namespace ArtiDoner.Models;

/// <summary>
/// Dükkanın iletişim bilgileri. Hem sitede hem KVKK metninde tek kaynaktan kullanılır.
/// Adres ve telefon herkese açık veri sorumlusu bilgisidir, sır değildir.
/// </summary>
public static class ShopInfo
{
    public const string Name = "Artı Döner";

    public const string Address =
        "Kayabaşı, Rabia Cd. Kayaşehir Merkez AVM İç Kapı No:34, 34494 Başakşehir/İstanbul";

    public const string PhoneDisplay = "0538 355 49 07";

    public const string PhoneHref = "+905383554907";

    public const string Email = "yunusyildirim57@hotmail.com";

    /// <summary>Adrese göre Google Haritalar araması açar.</summary>
    public static string MapUrl =>
        "https://www.google.com/maps/search/?api=1&query=" + Uri.EscapeDataString(Address);
}
