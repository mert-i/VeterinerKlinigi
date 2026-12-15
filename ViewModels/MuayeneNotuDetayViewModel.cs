using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

// Hayvan sahibinin tamamlanan randevuya ait muayene notunu salt okunur görüntülemesini sağlar.
public class MuayeneNotuDetayViewModel
{
    public int RandevuId { get; set; }

    public DateTime RandevuTarihi { get; set; }

    public RandevuDurumu Durum { get; set; }

    public int EvcilHayvanId { get; set; }

    public string EvcilHayvanAd { get; set; } = string.Empty;

    public string EvcilHayvanTur { get; set; } = string.Empty;

    public string VeterinerAdSoyad { get; set; } = string.Empty;

    public string HizmetAd { get; set; } = string.Empty;

    public string KlinikAd { get; set; } = string.Empty;

    public string? Tani { get; set; }

    public string? TedaviVeAciklama { get; set; }

    public DateTime? OlusturulmaTarihi { get; set; }

    public bool NotMevcutMu { get; set; }
}
