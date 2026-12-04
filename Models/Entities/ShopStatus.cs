using ArtiDoner.Models.Enums;

namespace ArtiDoner.Models.Entities;

/// <summary>
/// Tek satırlık dükkan durumu (Id = 1). Döner ve yoğunluk bilgisini anlık tutar.
/// </summary>
public class ShopStatus
{
    public int Id { get; set; }

    public DonerStatus DonerStatus { get; set; } = DonerStatus.Bol;

    public CrowdStatus CrowdStatus { get; set; } = CrowdStatus.Sakin;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
