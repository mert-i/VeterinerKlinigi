namespace VeterinerKlinigi.ViewModels;

// Evcil hayvan detay sayfasındaki muayene geçmişi tablosunun satır bilgisini taşır.
public class MuayeneGecmisiOgesiViewModel
{
    public int RandevuId { get; set; }

    public DateTime RandevuTarihi { get; set; }

    public string HizmetAd { get; set; } = string.Empty;

    public string VeterinerAdSoyad { get; set; } = string.Empty;

    public string Tani { get; set; } = string.Empty;

    public bool NotMevcutMu { get; set; }
}
