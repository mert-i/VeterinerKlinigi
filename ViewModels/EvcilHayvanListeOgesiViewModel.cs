namespace VeterinerKlinigi.ViewModels;

// Hayvanlarım listesinde her evcil hayvan satırının özet bilgisini taşır.
public class EvcilHayvanListeOgesiViewModel
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string Tur { get; set; } = string.Empty;

    public string Irk { get; set; } = string.Empty;

    public DateTime DogumTarihi { get; set; }

    public decimal Kilo { get; set; }

    public string? FotografYolu { get; set; }

    public int AsiSayisi { get; set; }

    public int YaklasanAsiSayisi { get; set; }

    public int RandevuSayisi { get; set; }
}
