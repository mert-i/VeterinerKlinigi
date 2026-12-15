namespace VeterinerKlinigi.ViewModels;

// Evcil hayvan detay sayfasında hayvan bilgilerini, aşı tablosunu ve muayene geçmişini taşır.
public class EvcilHayvanDetayViewModel
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string Tur { get; set; } = string.Empty;

    public string Irk { get; set; } = string.Empty;

    public DateTime DogumTarihi { get; set; }

    public decimal Kilo { get; set; }

    public string? FotografYolu { get; set; }

    public int RandevuSayisi { get; set; }

    public List<AsiKaydiListeOgesiViewModel> Asilar { get; set; } = [];

    public List<MuayeneGecmisiOgesiViewModel> MuayeneGecmisi { get; set; } = [];
}
