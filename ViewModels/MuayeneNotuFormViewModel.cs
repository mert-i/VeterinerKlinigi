using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

// Veteriner hekimin muayene notu yazma ve düzenleme formu için ViewModel.
public class MuayeneNotuFormViewModel
{
    public int RandevuId { get; set; }

    [Required(ErrorMessage = "Tanı alanı zorunludur.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "Tanı en az 3, en fazla 200 karakter olmalıdır.")]
    [Display(Name = "Tanı")]
    public string Tani { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tedavi ve açıklama alanı zorunludur.")]
    [StringLength(2000, ErrorMessage = "Tedavi ve açıklama en fazla 2000 karakter olabilir.")]
    [Display(Name = "Tedavi ve Açıklama")]
    public string TedaviVeAciklama { get; set; } = string.Empty;

    // Formda salt okunur gösterilecek randevu özet bilgileri.
    public DateTime RandevuTarihi { get; set; }

    public string EvcilHayvanAd { get; set; } = string.Empty;

    public string EvcilHayvanTur { get; set; } = string.Empty;

    public string HayvanSahibiAdSoyad { get; set; } = string.Empty;

    public string HizmetAd { get; set; } = string.Empty;

    public RandevuDurumu Durum { get; set; }

    public DateTime? OlusturulmaTarihi { get; set; }

    public bool NotMevcutMu { get; set; }
}
