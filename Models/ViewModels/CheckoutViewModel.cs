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

    [Display(Name = "Masada servis")]
    public bool WantsTable { get; set; }

    [Range(1, 11, ErrorMessage = "Bir masa seçin.")]
    [Display(Name = "Masa")]
    public int? TableNumber { get; set; }

    [Range(ShopHours.MinGuests, ShopHours.MaxGuests,
        ErrorMessage = "Kişi sayısı 1 ile 4 arasında olmalıdır.")]
    [Display(Name = "Kişi Sayısı")]
    public int? GuestCount { get; set; } = ShopHours.MinGuests;

    public CartView Cart { get; set; } = new();

    public IReadOnlyList<int> OccupiedTables { get; set; } = [];

    public bool ReservationAllowed { get; set; } = true;

    public string TodayHours { get; set; } = string.Empty;

    public bool IsOpenNow { get; set; }

    /// <summary>Test/geliştirme ortamında saat kuralı kapalıysa başlıkta "kapalıyız" yazılmaz.</summary>
    public bool HoursEnforced { get; set; } = true;

    /// <summary>E-posta doğrulama açık mı? Kapalıyken ilgili metinler gizlenir/değişir.</summary>
    public bool VerificationEnabled { get; set; } = true;

    public IReadOnlyList<DiningTable> Tables => DiningTables.All;

    public IReadOnlyList<(string Day, string Hours)> WeeklyHours => ShopHours.WeeklyHours();
}
