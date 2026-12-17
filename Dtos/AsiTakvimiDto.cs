namespace VeterinerKlinigi.Dtos;

// Evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını taşıyan özet DTO.
public class AsiTakvimiDto
{
    public bool HayvanBulundu { get; set; }

    public string? Mesaj { get; set; }

    public string EvcilHayvanAd { get; set; } = string.Empty;

    public string Tur { get; set; } = string.Empty;

    public string Irk { get; set; } = string.Empty;

    public List<AsiKaydiOzetDto> GecmisAsilar { get; set; } = [];

    public List<AsiKaydiOzetDto> YaklasanAsilar { get; set; } = [];
}

// Tek bir aşı kaydının tarih ve not bilgilerini taşır.
public class AsiKaydiOzetDto
{
    public string AsiAdi { get; set; } = string.Empty;

    public string YapildigiTarih { get; set; } = string.Empty;

    public string? SonrakiDozTarihi { get; set; }

    public string? Notlar { get; set; }
}

// MCP üzerinden randevu oluşturma sonucunu sade biçimde döndürür.
public class RandevuOlusturmaSonucDto
{
    public bool Basarili { get; set; }

    public int? RandevuId { get; set; }

    public string? Durum { get; set; }

    public string Mesaj { get; set; } = string.Empty;
}
