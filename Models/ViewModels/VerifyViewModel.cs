using System.ComponentModel.DataAnnotations;

namespace ArtiDoner.Models.ViewModels;

public sealed class VerifyViewModel
{
    [Required(ErrorMessage = "Sipariş kodu zorunludur.")]
    public string OrderCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğrulama kodunu girin.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Kod 6 haneli bir sayı olmalıdır.")]
    [Display(Name = "Doğrulama Kodu")]
    public string Code { get; set; } = string.Empty;

    public string MaskedEmail { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public int ItemCount { get; set; }

    public decimal Total { get; set; }

    public int RemainingAttempts { get; set; }

    public int SecondsUntilResend { get; set; }

    public bool Expired { get; set; }

    public string? DevCode { get; set; }
}
