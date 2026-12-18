namespace VeterinerKlinigi.Dtos;

// Seçilen hizmet ve tarih için uygun veteriner ve saat dilimi sonucunu taşır.
public class HizmetUygunlukDto
{
    public bool Basarili { get; set; }

    public bool HizmetBulundu { get; set; }

    public string? Mesaj { get; set; }

    public int HizmetId { get; set; }

    public string HizmetAd { get; set; } = string.Empty;

    public int SureDakika { get; set; }

    public decimal Ucret { get; set; }

    public string Tarih { get; set; } = string.Empty;

    public List<VeterinerUygunlukDto> Veterinerler { get; set; } = [];
}

// Hizmeti verebilen veterinerin bilgilerini ve o günkü boş saat dilimlerini taşır.
public class VeterinerUygunlukDto
{
    public int VeterinerId { get; set; }

    public string AdSoyad { get; set; } = string.Empty;

    public string UzmanlikAlani { get; set; } = string.Empty;

    public string KlinikAd { get; set; } = string.Empty;

    public List<SaatDilimiDto> UygunSaatler { get; set; } = [];
}

// Tek bir uygun randevu saat aralığını temsil eder.
public class SaatDilimiDto
{
    public string Baslangic { get; set; } = string.Empty;

    public string Bitis { get; set; } = string.Empty;
}
