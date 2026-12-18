namespace VeterinerKlinigi.ViewModels;

// Profil görüntüleme sayfası için kullanıcıya ait salt okunur bilgileri taşır.
public class ProfilGoruntuleViewModel
{
    public bool VeterinerMi { get; set; }

    public string RolEtiketi { get; set; } = string.Empty;

    public string AdSoyad { get; set; } = string.Empty;

    public string Telefon { get; set; } = string.Empty;

    public string Eposta { get; set; } = string.Empty;

    public string? Adres { get; set; }

    public string? UzmanlikAlani { get; set; }

    public string? KlinikAd { get; set; }

    public List<string> Hizmetler { get; set; } = [];
}
