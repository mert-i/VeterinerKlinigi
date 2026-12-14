namespace VeterinerKlinigi.ViewModels;

// Aşı kaydı silme onay ekranı için görüntüleme verilerini taşır.
public class AsiKaydiSilViewModel
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public string EvcilHayvanAd { get; set; } = string.Empty;

    public string AsiAdi { get; set; } = string.Empty;

    public DateTime YapildigiTarih { get; set; }

    public DateTime? SonrakiDozTarihi { get; set; }

    public string? Notlar { get; set; }
}
