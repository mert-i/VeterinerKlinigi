using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VeterinerKlinigi.ViewModels;

// Evcil hayvan ekleme ve düzenleme formları için doğrulama kurallı ViewModel.
public class EvcilHayvanFormViewModel : IValidatableObject
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Hayvan adı 1 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Tür 2 ile 50 karakter arasında olmalıdır.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Irk 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime? DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.1, 200, ErrorMessage = "Kilo 0,1 ile 200 kg arasında olmalıdır.")]
    [RegularExpression(@"^\d+(?:[,.]\d{1,2})?$", ErrorMessage = "Kilo virgül veya nokta kullanarak en fazla iki ondalık basamaklı olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    [Display(Name = "Fotoğraf (JPG/PNG, en fazla 2 MB)")]
    public IFormFile? FotografDosyasi { get; set; }

    // Düzenleme ekranında mevcut fotoğrafı önizlemek için tutulur.
    public string? MevcutFotografYolu { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DogumTarihi.HasValue && DogumTarihi.Value.Date > DateTime.Today)
        {
            yield return new ValidationResult(
                "Doğum tarihi gelecek bir tarih olamaz.",
                [nameof(DogumTarihi)]);
        }
    }
}
