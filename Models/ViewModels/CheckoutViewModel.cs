using System.ComponentModel.DataAnnotations;

namespace ArtiDoner.Models.ViewModels;

public sealed class CheckoutViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad soyad 3-100 karakter olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(255)]
    [Display(Name = "E-posta")]
    public string CustomerEmail { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Sipariş notu en fazla 500 karakter olabilir.")]
    [Display(Name = "Sipariş Notu")]
    public string? CustomerNote { get; set; }

    public CartView Cart { get; set; } = new();
}
