namespace VeterinerKlinigi.ViewModels;

// Aşı listesi sayfası için filtre ve yetki bilgisini taşır.
public class AsiKaydiIndexViewModel
{
    public int? SeciliEvcilHayvanId { get; set; }

    public string? SeciliEvcilHayvanAd { get; set; }

    public bool DuzenlemeYetkisiVarMi { get; set; }

    public bool HayvanSahibiMi { get; set; }

    public List<AsiKaydiListeOgesiViewModel> Asilar { get; set; } = [];
}
