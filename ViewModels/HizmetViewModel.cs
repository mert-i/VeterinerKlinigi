using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// Hizmet ekleme ve düzenleme formlarının ortak alanlarını tutar.
public class HizmetViewModel
{
    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Hizmet adı 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Açıklama en fazla 1000 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "Süre zorunludur.")]
    [Range(1, 480, ErrorMessage = "Süre 1 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int? SureDakika { get; set; }

    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Range(typeof(decimal), "0", "99999999.99", ErrorMessage = "Ücret 0 ile 99.999.999,99 arasında olmalıdır.")]
    [RegularExpression(@"^\d+(?:[,.]\d{1,2})?$", ErrorMessage = "Ücret virgül veya nokta kullanarak en fazla iki ondalık basamaklı olmalıdır.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret")]
    public decimal? Ucret { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir klinik seçilmelidir.")]
    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }
}
