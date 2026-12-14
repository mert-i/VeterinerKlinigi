using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// Hayvan sahibinin adımlı randevu alma formunu ve doğrulama kurallarını taşır.
public class RandevuAlViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçilmelidir.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçilmelidir.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçilmelidir.")]
    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateTime? Tarih { get; set; }

    [Required(ErrorMessage = "Uygun saat dilimi seçimi zorunludur.")]
    [Display(Name = "Saat Dilimi")]
    public TimeSpan? SecilenSaat { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Tarih.HasValue && Tarih.Value.Date < DateTime.Today)
        {
            yield return new ValidationResult(
                "Geçmiş bir tarih için randevu alınamaz.",
                [nameof(Tarih)]);
        }

        if (Tarih.HasValue && SecilenSaat.HasValue && Tarih.Value.Date.Add(SecilenSaat.Value) <= DateTime.Now)
        {
            yield return new ValidationResult(
                "Randevu tarihi ve saati gelecek bir zaman olmalıdır.",
                [nameof(SecilenSaat)]);
        }
    }
}
