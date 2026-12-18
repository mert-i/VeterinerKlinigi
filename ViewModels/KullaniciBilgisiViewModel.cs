namespace VeterinerKlinigi.ViewModels;

// Navbar sağ üst kullanıcı menüsü için görünen ad ve menü yetki bilgisini taşır.
public class KullaniciBilgisiViewModel
{
    public string GorunenAd { get; set; } = string.Empty;

    public bool ProfilVarMi { get; set; }
}
