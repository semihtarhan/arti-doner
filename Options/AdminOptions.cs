namespace ArtiDoner.Options;

public class AdminOptions
{
    public const string SectionName = "Admin";

    /// <summary>Esnaf giriş e-postası. Ortam değişkeni: Admin__Email</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Panelde gösterilecek ad.</summary>
    public string DisplayName { get; set; } = "Esnaf";

    /// <summary>
    /// Düz şifre. Verilirse uygulama açılışta PasswordHasher ile hash'ler ve bellekte tutar.
    /// Canlıda tercihen PasswordHash kullanın.
    /// </summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>Önceden üretilmiş PasswordHasher hash'i (Base64).</summary>
    public string PasswordHash { get; set; } = string.Empty;
}
