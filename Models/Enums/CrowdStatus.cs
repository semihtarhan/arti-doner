using System.ComponentModel;

namespace ArtiDoner.Models.Enums;

public enum CrowdStatus
{
    [Description("Sakin")]
    Sakin = 1,

    [Description("Orta Yoğun")]
    OrtaYogun = 2,

    [Description("Çok Yoğun")]
    CokYogun = 3
}
