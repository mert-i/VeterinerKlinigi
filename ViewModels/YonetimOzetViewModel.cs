namespace VeterinerKlinigi.ViewModels;

// Admin yönetim ana sayfasındaki özet istatistik kartlarını taşır.
public class YonetimOzetViewModel
{
    public int ToplamRandevuSayisi { get; set; }

    public int BekleyenRandevuSayisi { get; set; }

    public int HayvanSayisi { get; set; }

    public int VeterinerSayisi { get; set; }
}
