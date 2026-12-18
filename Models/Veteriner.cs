using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models;

// Klinikte görev yapan veteriner hekim.
// Bir veteriner bir kliniğe bağlıdır, birden çok hizmet verebilir (N-N),
// birden çok müsaitlik kaydı ve randevusu olabilir (1-N).
public class Veteriner
{
    public int Id { get; set; }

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

    // ASP.NET Core Identity kullanıcı anahtarı; veteriner yalnızca kendi randevularını görür.
    // Henüz zorunlu değil; giriş katmanı sonraki günde bağlanacak.
    [StringLength(450, ErrorMessage = "Kullanıcı kimliği en fazla 450 karakter olabilir.")]
    [Display(Name = "Kullanıcı Kimliği")]
    public string? IdentityUserId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir klinik seçilmelidir.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Display(Name = "Çalışıyor")]
    public bool Aktif { get; set; } = true;

    [ForeignKey(nameof(KlinikId))]
    public Klinik Klinik { get; set; } = null!;

    // Veterinerin verebildiği hizmetler (çoka çok).
    public ICollection<Hizmet> Hizmetler { get; set; } = [];

    // Haftalık müsaitlik aralıkları.
    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = [];

    // Veterinerin randevuları.
    public ICollection<Randevu> Randevular { get; set; } = [];
}
