using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinigi.Models;

// Kliniğin sunduğu hizmet (muayene, aşı, kısırlaştırma vb.).
// Bir hizmet bir kliniğe aittir, birden çok veteriner tarafından verilebilir (N-N)
// ve birden çok randevuda kullanılabilir (1-N).
public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Hizmet adı 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Açıklama en fazla 1000 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(1, 480, ErrorMessage = "Süre 1 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int SureDakika { get; set; }

    [Precision(10, 2)]
    [Range(0, 99999999.99, ErrorMessage = "Ücret 0 ile 99.999.999,99 arasında olmalıdır.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret")]
    public decimal Ucret { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir klinik seçilmelidir.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [ForeignKey(nameof(KlinikId))]
    public Klinik Klinik { get; set; } = null!;

    // Bu hizmeti verebilen veterinerler (çoka çok).
    public ICollection<Veteriner> Veterinerler { get; set; } = [];

    // Bu hizmet için alınan randevular.
    public ICollection<Randevu> Randevular { get; set; } = [];
}
