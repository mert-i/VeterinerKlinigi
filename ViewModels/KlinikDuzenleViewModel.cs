using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// Klinik düzenleme formuna ait alanları tutar; controller'a entity verilmez.
public class KlinikDuzenleViewModel : IValidatableObject
{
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

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Açılış Saati")]
    public TimeSpan? AcilisSaati { get; set; }

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Kapanış Saati")]
    public TimeSpan? KapanisSaati { get; set; }

    // Çalışma saatleri arasındaki ilişkiyi sunucu tarafında da doğrular.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AcilisSaati.HasValue && KapanisSaati.HasValue && KapanisSaati.Value <= AcilisSaati.Value)
        {
            yield return new ValidationResult(
                "Kapanış saati açılış saatinden sonra olmalıdır.",
                [nameof(KapanisSaati)]);
        }
    }
}
