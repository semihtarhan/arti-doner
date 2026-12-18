namespace ArtiDoner.Options;

public class VerificationOptions
{
    public const string SectionName = "Verification";

    /// <summary>
    /// false: e-posta doğrulama geçici olarak kapalıdır. Siparişler doğrulama kodu
    /// gönderilmeden doğrudan "Alındı" durumunda mutfağa/esnaf paneline düşer.
    /// Tekrar açmak için appsettings/env üzerinden true yapın (Pepper ve SMTP gerekir).
    /// </summary>
    public bool Enabled { get; set; } = true;

    public int ExpiryMinutes { get; set; } = 10;

    public int MaxAttempts { get; set; } = 5;

    public int ResendCooldownSeconds { get; set; } = 60;

    public int MaxResendsPerHour { get; set; } = 3;

    /// <summary>6 haneli kodların HMAC anahtarı. Ortam değişkeninden gelir, repoya yazılmaz.</summary>
    public string Pepper { get; set; } = string.Empty;

    public TimeSpan Expiry => TimeSpan.FromMinutes(ExpiryMinutes);

    public TimeSpan ResendCooldown => TimeSpan.FromSeconds(ResendCooldownSeconds);
}
