using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

// Evcil hayvanın sahibi olan kişi.
// IdentityUserId ileride ASP.NET Core Identity kullanıcısı ile eşleştirilir.
// Bir sahibin birden çok evcil hayvanı olabilir (1-N).
public class HayvanSahibi
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Ad soyad 3 ile 150 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, MinimumLength = 10, ErrorMessage = "Telefon 10 ile 20 karakter arasında olmalıdır.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(150, ErrorMessage = "E-posta en fazla 150 karakter olabilir.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Adres 5 ile 500 karakter arasında olmalıdır.")]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = string.Empty;

    // ASP.NET Core Identity kullanıcı anahtarı; henüz zorunlu değil.
    [StringLength(450, ErrorMessage = "Kullanıcı kimliği en fazla 450 karakter olabilir.")]
    [Display(Name = "Kullanıcı Kimliği")]
    public string? IdentityUserId { get; set; }

    // Sahibe ait evcil hayvanlar.
    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = [];
}
