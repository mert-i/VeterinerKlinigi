namespace VeterinerKlinigi.ViewModels;

// Aşı tablolarında satır verisini ve yaklaşan doz durumunu taşır.
public class AsiKaydiListeOgesiViewModel
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public string EvcilHayvanAd { get; set; } = string.Empty;

    public string AsiAdi { get; set; } = string.Empty;

    public DateTime YapildigiTarih { get; set; }

    public DateTime? SonrakiDozTarihi { get; set; }

    public string? Notlar { get; set; }

    // Sonraki doz tarihine kalan gün sayısını hesaplar.
    public int? SonrakiDozaKalanGun =>
        SonrakiDozTarihi.HasValue
            ? (SonrakiDozTarihi.Value.Date - DateTime.Today).Days
            : null;

    // Sonraki doz tarihi bugün dahil 14 gün içindeyse uyarı rozeti gösterilir.
    public bool YaklasanDozMu => SonrakiDozaKalanGun is >= 0 and <= 14;

    public bool GecikmisDozMu => SonrakiDozaKalanGun is < 0;
}
