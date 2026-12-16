namespace VeterinerKlinigi.Dtos;

// API üzerinden istemciye döndürülecek hizmet bilgilerini taşıyan DTO.
public class HizmetDto
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string? Aciklama { get; set; }

    public int SureDakika { get; set; }

    public decimal Ucret { get; set; }
}

