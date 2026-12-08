using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinigi.Models;

// Hayvan sahibine ait hasta kaydı.
// Bir hayvanın birden çok aşı kaydı ve randevusu olabilir (1-N).
public class EvcilHayvan
{
    public int Id { get; set; }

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

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime DogumTarihi { get; set; }

    [Precision(5, 2)]
    [Range(0.01, 999.99, ErrorMessage = "Kilo 0,01 ile 999,99 arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    [StringLength(500, ErrorMessage = "Fotoğraf yolu en fazla 500 karakter olabilir.")]
    [Display(Name = "Fotoğraf")]
    public string? FotografYolu { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hayvan sahibi seçilmelidir.")]
    [Display(Name = "Hayvan Sahibi")]
    public int HayvanSahibiId { get; set; }

    [ForeignKey(nameof(HayvanSahibiId))]
    public HayvanSahibi HayvanSahibi { get; set; } = null!;

    // Hayvana uygulanan aşılar.
    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = [];

    // Hayvanın randevuları.
    public ICollection<Randevu> Randevular { get; set; } = [];
}
