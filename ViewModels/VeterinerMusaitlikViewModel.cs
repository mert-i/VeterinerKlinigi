using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// Müsaitlik ekleme/düzenleme formu ve saatler arası ilişki doğrulaması.
public class VeterinerMusaitlikViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Veteriner seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçilmelidir.")]
    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Range(0, 6, ErrorMessage = "Geçerli bir gün seçilmelidir.")]
    [Display(Name = "Gün")]
    public DayOfWeek? Gun { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan? BaslangicSaati { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeSpan? BitisSaati { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BaslangicSaati.HasValue && BitisSaati.HasValue && BitisSaati.Value <= BaslangicSaati.Value)
        {
            yield return new ValidationResult(
                "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                [nameof(BitisSaati)]);
        }
    }
}
