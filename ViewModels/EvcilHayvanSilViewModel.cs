namespace VeterinerKlinigi.ViewModels;

// Evcil hayvan silme onay ekranı için görüntüleme verilerini taşır.
public class EvcilHayvanSilViewModel
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string Tur { get; set; } = string.Empty;

    public string Irk { get; set; } = string.Empty;

    public DateTime DogumTarihi { get; set; }

    public decimal Kilo { get; set; }

    public string? FotografYolu { get; set; }

    public bool RandevusuVarMi { get; set; }
}
