namespace ArtiDoner.Services;

public sealed class ConsoleEmailSender(ILogger<ConsoleEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string htmlBody, string textBody, CancellationToken cancellationToken = default)
    {
        logger.LogWarning(
            "SMTP yapılandırılmadı. E-posta konsola yazıldı.\nAlıcı: {To}\nKonu: {Subject}\n---\n{Body}\n---",
            to,
            subject,
            textBody);

        return Task.CompletedTask;
    }
}
