using System.ComponentModel.DataAnnotations;

namespace ArtiDoner.Models.Entities;

public class PickupOrderItem
{
    public int Id { get; set; }

    public int PickupOrderId { get; set; }

    public PickupOrder PickupOrder { get; set; } = null!;

    /// <summary>Ürün silinse bile sipariş geçmişi bozulmasın diye nullable.</summary>
    public int? MenuItemId { get; set; }

    public MenuItem? MenuItem { get; set; }

    [Required]
    [StringLength(120)]
    public string MenuItemNameSnapshot { get; set; } = string.Empty;

    /// <summary>
    /// Sipariş anındaki içerik/ekstra özeti (ör. "Soğan, Acı Sos; Turşu yok").
    /// Fiyat hesabı için kullanılmaz, yalnızca mutfak ve geçmiş kaydı içindir.
    /// </summary>
    [StringLength(300)]
    public string AddOnsSummarySnapshot { get; set; } = string.Empty;

    [Range(1, 99)]
    public int Quantity { get; set; }

    public decimal LineTotal { get; set; }
}
