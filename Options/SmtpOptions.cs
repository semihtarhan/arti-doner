namespace ArtiDoner.Options;

public class SmtpOptions
{
    public const string SectionName = "Smtp";

    /// <summary>Boşsa geliştirme modunda kod konsola yazılır.</summary>
    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 587;

    public bool UseStartTls { get; set; } = true;

    public string User { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string FromAddress { get; set; } = "no-reply@artidoner.example";

    public string FromName { get; set; } = "Artı Döner";
}
