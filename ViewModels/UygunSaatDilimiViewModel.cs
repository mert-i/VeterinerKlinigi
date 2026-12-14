namespace VeterinerKlinigi.ViewModels;

// Uygun saat dilimi seçeneklerini formda ve JSON çıktısında temsil eder.
public class UygunSaatDilimiViewModel
{
    public TimeSpan Baslangic { get; set; }

    public TimeSpan Bitis { get; set; }

    public string Deger => Baslangic.ToString(@"hh\:mm");

    public string Etiket => $"{Baslangic:hh\\:mm} - {Bitis:hh\\:mm}";
}
