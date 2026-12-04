namespace ArtiDoner.Options;

public class VerificationOptions
{
    public const string SectionName = "Verification";

    public int ExpiryMinutes { get; set; } = 10;

    public int MaxAttempts { get; set; } = 5;

    public int ResendCooldownSeconds { get; set; } = 60;

    public int MaxResendsPerHour { get; set; } = 3;

    /// <summary>6 haneli kodların HMAC anahtarı. Ortam değişkeninden gelir, repoya yazılmaz.</summary>
    public string Pepper { get; set; } = string.Empty;

    public TimeSpan Expiry => TimeSpan.FromMinutes(ExpiryMinutes);

    public TimeSpan ResendCooldown => TimeSpan.FromSeconds(ResendCooldownSeconds);
}
