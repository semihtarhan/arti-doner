using System.ComponentModel.DataAnnotations;
using ArtiDoner.Models.Enums;

namespace ArtiDoner.Models.Entities;

public class PickupOrder
{
    public int Id { get; set; }

    /// <summary>Müşteriye gösterilen kısa takip kodu (ör. AD-7K3P9).</summary>
    [Required]
    [StringLength(20)]
    public string OrderCode { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    [Required]
    [StringLength(255)]
    [EmailAddress]
    public string CustomerEmail { get; set; } = string.Empty;

    public OrderType OrderType { get; set; } = OrderType.Pickup;

    [StringLength(500)]
    public string? CustomerNote { get; set; }

    /// <summary>Masada servis istendiyse seçilen masa numarası (1-11).</summary>
    public int? TableNumber { get; set; }

    /// <summary>Masa rezervasyonundaki kişi sayısı.</summary>
    public int? GuestCount { get; set; }

    public decimal TotalPrice { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.PendingVerification;

    public bool IsEmailVerified { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<PickupOrderItem> Items { get; set; } = [];

    public ICollection<OrderVerificationCode> VerificationCodes { get; set; } = [];
}
