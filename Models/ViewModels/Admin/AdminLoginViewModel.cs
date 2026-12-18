using System.ComponentModel.DataAnnotations;

namespace ArtiDoner.Models.ViewModels.Admin;

public sealed class AdminLoginViewModel
{
    [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
    [StringLength(60, ErrorMessage = "Kullanıcı adı en fazla 60 karakter olabilir.")]
    [Display(Name = "Kullanıcı Adı")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
