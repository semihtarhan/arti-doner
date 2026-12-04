namespace ArtiDoner.Models.Enums;

public static class StatusDisplay
{
    public static string Tone(this DonerStatus status) => status switch
    {
        DonerStatus.Bol => "success",
        DonerStatus.AzKaldi => "warning",
        _ => "danger"
    };

    public static string Tone(this CrowdStatus status) => status switch
    {
        CrowdStatus.Sakin => "success",
        CrowdStatus.OrtaYogun => "warning",
        _ => "danger"
    };

    public static string Tone(this OrderStatus status) => status switch
    {
        OrderStatus.PendingVerification => "muted",
        OrderStatus.Received => "info",
        OrderStatus.Preparing => "warning",
        OrderStatus.ReadyForPickup => "success",
        OrderStatus.Delivered => "muted",
        _ => "danger"
    };
}
