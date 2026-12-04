using System.ComponentModel;

namespace ArtiDoner.Models.Enums;

public enum OrderStatus
{
    [Description("Doğrulama Bekliyor")]
    PendingVerification = 1,

    [Description("Alındı")]
    Received = 2,

    [Description("Hazırlanıyor")]
    Preparing = 3,

    [Description("Gel-Al'a Hazır")]
    ReadyForPickup = 4,

    [Description("Teslim Edildi")]
    Delivered = 5,

    [Description("İptal")]
    Cancelled = 6
}
