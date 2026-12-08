using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinigi.Models;

// Evcil hayvan, veteriner, hizmet ve klinik ile bağlı randevu kaydı.
// Muayene notu ile bire bir ilişkilidir; not henüz yazılmamış olabilir.
public class Randevu
{
    public int Id { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Randevu Tarihi")]
    public DateTime RandevuTarihi { get; set; }

    [Range(1, 480, ErrorMessage = "Süre 1 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int SureDakika { get; set; }

    [Precision(10, 2)]
    [Range(0, 99999999.99, ErrorMessage = "Ücret 0 ile 99.999.999,99 arasında olmalıdır.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçilmelidir.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [ForeignKey(nameof(EvcilHayvanId))]
    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçilmelidir.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [ForeignKey(nameof(VeterinerId))]
    public Veteriner Veteriner { get; set; } = null!;

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçilmelidir.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [ForeignKey(nameof(HizmetId))]
    public Hizmet Hizmet { get; set; } = null!;

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir klinik seçilmelidir.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [ForeignKey(nameof(KlinikId))]
    public Klinik Klinik { get; set; } = null!;

    // Randevuya ait tek muayene notu (1-1). Not yoksa null kalır.
    public MuayeneNotu? MuayeneNotu { get; set; }
}
