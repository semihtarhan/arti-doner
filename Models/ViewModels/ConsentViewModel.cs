using System.ComponentModel.DataAnnotations;

namespace ArtiDoner.Models.ViewModels;

public sealed class ConsentViewModel
{
    public string CustomerName { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public string? CustomerNote { get; set; }

    public int? TableNumber { get; set; }

    public int? GuestCount { get; set; }

    public CartView Cart { get; set; } = new();

    public string TextVersion { get; set; } = string.Empty;

    public int RetentionDays { get; set; }

    public bool Accepted { get; set; }

    /// <summary>Metnin sonuna kadar kaydırıldığını doğrulayan işaret (istemci tarafı).</summary>
    [Required(ErrorMessage = "Metnin tamamını okumadan onay veremezsiniz.")]
    public string? ReadToEnd { get; set; }

    public string? Error { get; set; }
}
