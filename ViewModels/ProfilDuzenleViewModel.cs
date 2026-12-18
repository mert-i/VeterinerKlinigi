using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// HayvanSahibi ve Veteriner profil düzenleme formu verilerini taşır; e-posta yalnızca gösterim içindir.
public class ProfilDuzenleViewModel
{
    public bool VeterinerMi { get; set; }

    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Ad soyad 3 ile 150 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, MinimumLength = 10, ErrorMessage = "Telefon 10 ile 20 karakter arasında olmalıdır.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [StringLength(500, MinimumLength = 5, ErrorMessage = "Adres 5 ile 500 karakter arasında olmalıdır.")]
    [Display(Name = "Adres (isteğe bağlı)")]
    public string? Adres { get; set; }

    [StringLength(100, MinimumLength = 2, ErrorMessage = "Uzmanlık alanı 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string? UzmanlikAlani { get; set; }
}
