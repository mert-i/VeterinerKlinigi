using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

// Admin randevu düzenleme ekranı için yalnızca tarih-saati düzenlenebilir form modeli.
public class AdminRandevuDuzenleViewModel
{
    public int Id { get; set; }

    public string EvcilHayvanAd { get; set; } = string.Empty;

    public string HayvanSahibiAdSoyad { get; set; } = string.Empty;

    public string VeterinerAdSoyad { get; set; } = string.Empty;

    public string HizmetAd { get; set; } = string.Empty;

    public string KlinikAd { get; set; } = string.Empty;

    public int SureDakika { get; set; }

    public decimal Ucret { get; set; }

    [BindNever]
    public RandevuDurumu MevcutDurum { get; set; }

    [Required(ErrorMessage = "Randevu tarihi ve saati zorunludur.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Tarih ve Saat")]
    public DateTime? RandevuTarihi { get; set; }
}
