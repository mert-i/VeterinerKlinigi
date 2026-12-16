namespace VeterinerKlinigi.Dtos;

// API üzerinden istemciye döndürülecek veteriner bilgilerini taşıyan DTO.
// Hassas veya dahili alanlar (Eposta, IdentityUserId vb.) bilerek dahil edilmez.
public class VeterinerDto
{
    public int Id { get; set; }

    public string AdSoyad { get; set; } = string.Empty;

    public string UzmanlikAlani { get; set; } = string.Empty;

    public string KlinikAd { get; set; } = string.Empty;

    public List<HizmetDto> Hizmetler { get; set; } = [];
}

