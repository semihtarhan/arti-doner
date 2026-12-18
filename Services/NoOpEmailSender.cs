namespace ArtiDoner.Services;

/// <summary>
/// E-posta doğrulama kapalıyken (Verification:Enabled = false) kullanılan gönderici.
/// Hiçbir bağlantı açmaz, hiçbir e-posta göndermez; SMTP yapılandırması gerekmez.
/// </summary>
public sealed class NoOpEmailSender(ILogger<NoOpEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string htmlBody, string textBody, CancellationToken cancellationToken = default)
    {
        logger.LogDebug("E-posta gönderimi atlandı (doğrulama kapalı). Alıcı: {To}, Konu: {Subject}", to, subject);
        return Task.CompletedTask;
    }
}
