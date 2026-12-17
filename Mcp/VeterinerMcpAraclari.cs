using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

// Veteriner kliniği randevu ve aşı işlemlerini MCP araçları olarak dışa açar.
// Tüm iş kuralları ve sahiplik kontrolleri IRandevuServisi üzerinden yürütülür.
[McpServerToolType]
public class VeterinerMcpAraclari(
    IRandevuServisi randevuServisi,
    IHttpContextAccessor httpContextAccessor)
{
    private static readonly string[] DesteklenenTarihBicimleri =
    [
        "yyyy-MM-dd",
        "dd.MM.yyyy",
        "dd/MM/yyyy"
    ];

    private static readonly string[] DesteklenenSaatBicimleri =
    [
        @"hh\:mm",
        @"h\:mm",
        @"hh\:mm\:ss"
    ];

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet ve tarih için o gün hizmeti verebilen veterinerleri ve uygun saat dilimlerini listeler.")]
    public async Task<HizmetUygunlukDto> UygunSaatler(
        [Description("Hizmet numarası (ID).")] int hizmetId,
        [Description("Randevu tarihi (YYYY-AA-GG biçiminde, örn: 2026-12-21).")] string tarih)
    {
        if (!TarihAyristir(tarih, out var ayristirilmisTarih))
        {
            return new HizmetUygunlukDto
            {
                Basarili = false,
                HizmetId = hizmetId,
                Tarih = tarih,
                Mesaj = "Geçersiz tarih biçimi. Lütfen tarihi YYYY-AA-GG (örn: 2026-12-21) biçiminde giriniz."
            };
        }

        return await randevuServisi.HizmetIcinUygunSaatleriGetirAsync(hizmetId, ayristirilmisTarih);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Yalnızca giriş yapan hayvan sahibine ait evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını döndürür.")]
    public async Task<AsiTakvimiDto> AsiTakvimi(
        [Description("Giriş yapan kullanıcıya ait evcil hayvanın adı (örn: Pamuk).")] string hayvanAdi)
    {
        var kullaniciId = KullaniciIdGetir();
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return new AsiTakvimiDto
            {
                HayvanBulundu = false,
                Mesaj = "Kullanıcı kimliği doğrulanamadı."
            };
        }

        return await randevuServisi.SahipEvcilHayvanAsiTakvimiGetirAsync(kullaniciId, hayvanAdi);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Giriş yapan hayvan sahibine ait evcil hayvan için 'Bekliyor' durumunda randevu oluşturur; çakışma veya kural hatası varsa nedenini Türkçe açıklar.")]
    public async Task<RandevuOlusturmaSonucDto> RandevuOlustur(
        [Description("Giriş yapan kullanıcıya ait evcil hayvanın adı (örn: Pamuk).")] string hayvanAdi,
        [Description("Hizmet numarası (ID).")] int hizmetId,
        [Description("Veteriner numarası (ID).")] int veterinerId,
        [Description("Randevu tarihi (YYYY-AA-GG biçiminde, örn: 2026-12-21).")] string tarih,
        [Description("Randevu saati (SS:DD biçiminde, örn: 09:00).")] string saat)
    {
        var kullaniciId = KullaniciIdGetir();
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return new RandevuOlusturmaSonucDto
            {
                Basarili = false,
                Mesaj = "Kullanıcı kimliği doğrulanamadı."
            };
        }

        if (!TarihAyristir(tarih, out var ayristirilmisTarih))
        {
            return new RandevuOlusturmaSonucDto
            {
                Basarili = false,
                Mesaj = "Geçersiz tarih biçimi. Lütfen tarihi YYYY-AA-GG (örn: 2026-12-21) biçiminde giriniz."
            };
        }

        if (!SaatAyristir(saat, out var ayristirilmisSaat))
        {
            return new RandevuOlusturmaSonucDto
            {
                Basarili = false,
                Mesaj = "Geçersiz saat biçimi. Lütfen saati SS:DD (örn: 09:00) biçiminde giriniz."
            };
        }

        var sonuc = await randevuServisi.HayvanAdiylaRandevuOlusturAsync(
            kullaniciId,
            hayvanAdi,
            hizmetId,
            veterinerId,
            ayristirilmisTarih,
            ayristirilmisSaat);

        if (!sonuc.Basarili)
        {
            return new RandevuOlusturmaSonucDto
            {
                Basarili = false,
                Mesaj = sonuc.HataMesaji ?? (sonuc.KayitBulunamadi
                    ? "İlgili kayıt bulunamadı."
                    : "Randevu oluşturulamadı.")
            };
        }

        return new RandevuOlusturmaSonucDto
        {
            Basarili = true,
            RandevuId = sonuc.RandevuId,
            Durum = "Bekliyor",
            Mesaj = $"Randevu başarıyla oluşturuldu (Randevu No: {sonuc.RandevuId}, Durum: Bekliyor)."
        };
    }

    private string? KullaniciIdGetir() =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

    private static bool TarihAyristir(string? tarihMetni, out DateTime tarih)
    {
        tarih = default;
        if (string.IsNullOrWhiteSpace(tarihMetni))
        {
            return false;
        }

        var temiz = tarihMetni.Trim();
        return DateTime.TryParseExact(
                   temiz,
                   DesteklenenTarihBicimleri,
                   CultureInfo.InvariantCulture,
                   DateTimeStyles.None,
                   out tarih)
               || DateTime.TryParse(
                   temiz,
                   CultureInfo.GetCultureInfo("tr-TR"),
                   DateTimeStyles.None,
                   out tarih);
    }

    private static bool SaatAyristir(string? saatMetni, out TimeSpan saat)
    {
        saat = default;
        if (string.IsNullOrWhiteSpace(saatMetni))
        {
            return false;
        }

        var temiz = saatMetni.Trim();
        return TimeSpan.TryParseExact(
            temiz,
            DesteklenenSaatBicimleri,
            CultureInfo.InvariantCulture,
            out saat);
    }
}
