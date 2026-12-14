using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

// Aşı kaydı ekleme ve düzenleme formları için tarih kurallı ViewModel.
public class AsiKaydiFormViewModel : IValidatableObject
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçilmelidir.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    // Sabit bir hayvan için form açıldığında başlıkta adını göstermek için kullanılır.
    public string? EvcilHayvanAd { get; set; }

    // Hayvan seçimi kilitliyse formda değiştirilemez.
    public bool HayvanSecimiKilitli { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Aşı adı 2 ile 150 karakter arasında olmalıdır.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateTime? YapildigiTarih { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(1000, ErrorMessage = "Notlar en fazla 1000 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (YapildigiTarih.HasValue && YapildigiTarih.Value.Date > DateTime.Today)
        {
            yield return new ValidationResult(
                "Yapıldığı tarih gelecek bir tarih olamaz.",
                [nameof(YapildigiTarih)]);
        }

        if (YapildigiTarih.HasValue && SonrakiDozTarihi.HasValue && SonrakiDozTarihi.Value.Date <= YapildigiTarih.Value.Date)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.",
                [nameof(SonrakiDozTarihi)]);
        }
    }
}
