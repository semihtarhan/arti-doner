using System.ComponentModel.DataAnnotations;

namespace ArtiDoner.Models.Entities;

public class OrderVerificationCode
{
    public int Id { get; set; }

    public int PickupOrderId { get; set; }

    public PickupOrder PickupOrder { get; set; } = null!;

    /// <summary>6 haneli kodun HMAC ile üretilmiş hash'i; düz kod asla saklanmaz.</summary>
    [Required]
    [StringLength(128)]
    public string CodeHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public int AttemptCount { get; set; }

    public bool IsUsed { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
