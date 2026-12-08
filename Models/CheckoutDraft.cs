namespace ArtiDoner.Models;

/// <summary>
/// Checkout ile KVKK onayı arasında taşınan sipariş bilgileri.
/// Kişisel veriler URL'de veya gizli alanda değil, oturumda tutulur.
/// </summary>
public sealed class CheckoutDraft
{
    public string CustomerName { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public string? CustomerNote { get; set; }

    public int? TableNumber { get; set; }

    public int? GuestCount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
