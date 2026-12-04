using System.ComponentModel;

namespace ArtiDoner.Models.Enums;

public enum DonerStatus
{
    [Description("Bol")]
    Bol = 1,

    [Description("Az Kaldı")]
    AzKaldi = 2,

    [Description("Tükendi")]
    Tukendi = 3
}
