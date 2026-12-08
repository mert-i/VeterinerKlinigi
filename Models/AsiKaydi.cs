using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models;

// Evcil hayvana uygulanan aşı kaydı.
// Her kayıt tek bir evcil hayvana aittir (N-1).
public class AsiKaydi
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Aşı adı 2 ile 150 karakter arasında olmalıdır.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateTime YapildigiTarih { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(1000, ErrorMessage = "Notlar en fazla 1000 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçilmelidir.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [ForeignKey(nameof(EvcilHayvanId))]
    public EvcilHayvan EvcilHayvan { get; set; } = null!;
}
