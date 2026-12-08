using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models;

// Tamamlanan randevuya ait tanı ve tedavi notu.
// Her not yalnızca bir randevuya bağlıdır (1-1); RandevuId benzersiz yabancı anahtardır.
public class MuayeneNotu
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Tanı zorunludur.")]
    [StringLength(500, MinimumLength = 2, ErrorMessage = "Tanı 2 ile 500 karakter arasında olmalıdır.")]
    [Display(Name = "Tanı")]
    public string Tani { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tedavi ve açıklama zorunludur.")]
    [StringLength(2000, MinimumLength = 2, ErrorMessage = "Tedavi ve açıklama 2 ile 2000 karakter arasında olmalıdır.")]
    [Display(Name = "Tedavi ve Açıklama")]
    public string TedaviVeAciklama { get; set; } = string.Empty;

    [DataType(DataType.DateTime)]
    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir randevu seçilmelidir.")]
    [Display(Name = "Randevu")]
    public int RandevuId { get; set; }

    [ForeignKey(nameof(RandevuId))]
    public Randevu Randevu { get; set; } = null!;
}
