using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VeterinerKlinigi.ViewModels;

// Evcil hayvan ekleme ve düzenleme formları için doğrulama kurallı ViewModel.
public class EvcilHayvanFormViewModel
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

    [Required(ErrorMessage = "Yaş zorunludur.")]
    [Range(0, 40, ErrorMessage = "Yaş 0 ile 40 arasında olmalıdır.")]
    [Display(Name = "Yaş")]
    public int? Yas { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.1, 200, ErrorMessage = "Kilo 0,1 ile 200 kg arasında olmalıdır.")]
    [RegularExpression(@"^\d+(?:[,.]\d{1,2})?$", ErrorMessage = "Kilo virgül veya nokta kullanarak en fazla iki ondalık basamaklı olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    [Display(Name = "Fotoğraf (JPG/PNG, en fazla 2 MB)")]
    public IFormFile? FotografDosyasi { get; set; }

    // Düzenleme ekranında mevcut fotoğrafı önizlemek için tutulur.
    public string? MevcutFotografYolu { get; set; }
}
