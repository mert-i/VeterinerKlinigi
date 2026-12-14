using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

// Randevu listelerinde (sahip, veteriner, admin) ortak satır bilgisini taşır.
public class RandevuListeOgesiViewModel
{
    public int Id { get; set; }

    public DateTime RandevuTarihi { get; set; }

    public int SureDakika { get; set; }

    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; }

    public int EvcilHayvanId { get; set; }

    public string EvcilHayvanAd { get; set; } = string.Empty;

    public string EvcilHayvanTur { get; set; } = string.Empty;

    public string HayvanSahibiAdSoyad { get; set; } = string.Empty;

    public string HayvanSahibiTelefon { get; set; } = string.Empty;

    public int VeterinerId { get; set; }

    public string VeterinerAdSoyad { get; set; } = string.Empty;

    public int HizmetId { get; set; }

    public string HizmetAd { get; set; } = string.Empty;

    public string KlinikAd { get; set; } = string.Empty;
}
