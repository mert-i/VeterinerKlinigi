namespace VeterinerKlinigi.ViewModels;

// HTTP durum kodu sayfalarında (404, 403 vb.) Türkçe başlık ve açıklama bilgisini taşır.
public class DurumKoduViewModel
{
    public int? Kod { get; set; }

    public string Baslik { get; set; } = string.Empty;

    public string Aciklama { get; set; } = string.Empty;
}
