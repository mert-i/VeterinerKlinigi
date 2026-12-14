namespace VeterinerKlinigi.ViewModels;

// Evcil hayvan detay sayfasında hayvan bilgilerini ve aşı tablosunu taşır.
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
}
