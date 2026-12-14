using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

// Randevu iptal ve silme onay ekranları için özet bilgiyi taşır.
public class RandevuOnayViewModel
{
    public int Id { get; set; }

    public DateTime RandevuTarihi { get; set; }

    public int SureDakika { get; set; }

    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; }

    public string EvcilHayvanAd { get; set; } = string.Empty;

    public string HayvanSahibiAdSoyad { get; set; } = string.Empty;

    public string VeterinerAdSoyad { get; set; } = string.Empty;

    public string HizmetAd { get; set; } = string.Empty;

    public string KlinikAd { get; set; } = string.Empty;
}
