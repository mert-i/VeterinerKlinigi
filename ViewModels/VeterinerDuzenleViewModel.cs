using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// Veteriner düzenleme formunda şifre alanı bulunmaz; hizmet ilişkileri güncellenir.
public class VeterinerDuzenleViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Ad soyad 3 ile 150 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Uzmanlık alanı 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string UzmanlikAlani { get; set; } = string.Empty;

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

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir klinik seçilmelidir.")]
    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }

    [Display(Name = "Çalışıyor")]
    public bool Aktif { get; set; } = true;

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> HizmetIdleri { get; set; } = [];
}
