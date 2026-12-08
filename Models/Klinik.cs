using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

// Kliniğin kimlik ve çalışma bilgileri.
// Bir kliniğin birden çok hizmeti, veterineri ve randevusu olabilir (1-N).
public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Klinik adı 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Adres 5 ile 500 karakter arasında olmalıdır.")]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, MinimumLength = 10, ErrorMessage = "Telefon 10 ile 20 karakter arasında olmalıdır.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [Display(Name = "Açılış Saati")]
    [DataType(DataType.Time)]
    public TimeSpan AcilisSaati { get; set; }

    [Display(Name = "Kapanış Saati")]
    [DataType(DataType.Time)]
    public TimeSpan KapanisSaati { get; set; }

    // Bu kliniğe ait hizmetler.
    public ICollection<Hizmet> Hizmetler { get; set; } = [];

    // Bu klinikte görev yapan veterinerler.
    public ICollection<Veteriner> Veterinerler { get; set; } = [];

    // Bu klinikte oluşturulan randevular.
    public ICollection<Randevu> Randevular { get; set; } = [];
}
