namespace VeterinerKlinigi.Services;

// Tüm veterinerler ve günler için geçerli sabit çalışma kurallarını tanımlar.
public static class CalismaKurallari
{
    public static readonly TimeSpan VarsayilanBaslangicSaati = new(9, 0, 0);
    public static readonly TimeSpan VarsayilanBitisSaati = new(18, 0, 0);

    public static readonly TimeSpan OgleArasiBaslangic = new(12, 0, 0);
    public static readonly TimeSpan OgleArasiBitis = new(13, 0, 0);

    public static readonly DayOfWeek[] HaftaIciGunleri =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday
    ];

    // Verilen saat aralığının sabit öğle arasıyla [12:00, 13:00) çakışıp çakışmadığını denetler.
    public static bool OgleArasiIleCakisiyorMu(TimeSpan baslangicSaati, TimeSpan bitisSaati) =>
        baslangicSaati < OgleArasiBitis && bitisSaati > OgleArasiBaslangic;
}
