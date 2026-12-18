namespace VeterinerKlinigi.Dtos;

// Hizmet türüne göre tamamlanan randevu sayısı ve toplam ciro raporunu taşır.
public class HizmetOzetRaporDto
{
    public int HizmetId { get; set; }

    public string HizmetAd { get; set; } = string.Empty;

    public int RandevuSayisi { get; set; }

    public decimal ToplamCiro { get; set; }
}
