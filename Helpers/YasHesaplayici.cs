namespace VeterinerKlinigi.Helpers;

// Evcil hayvanın doğum tarihinden tam yaşını doğum gününü dikkate alarak hesaplar.
public static class YasHesaplayici
{
    public static int YasHesapla(DateTime dogumTarihi, DateTime? referansTarih = null)
    {
        var bugun = (referansTarih ?? DateTime.Today).Date;
        var dogum = dogumTarihi.Date;

        var yas = bugun.Year - dogum.Year;
        if (dogum > bugun.AddYears(-yas))
        {
            yas--;
        }

        return Math.Max(0, yas);
    }
}
