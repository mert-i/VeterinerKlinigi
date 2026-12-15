using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

// Uygulama başlangıcında varsayılan rolleri, yönetici hesabını ve Development demo verilerini oluşturur.
public static class BaslangicVerisi
{
    private static readonly string[] VarsayilanRoller = ["Admin", "Veteriner", "HayvanSahibi"];
    private const string AdminEposta = "b231210012@sakarya.edu.tr";
    private const string AdminSifre = "sau";

    private const string DemoVeteriner1Eposta = "veteriner1@klinik.com";
    private const string DemoVeteriner2Eposta = "veteriner2@klinik.com";
    private const string DemoSahipEposta = "sahip@klinik.com";
    private const string DemoSifre = "123";

    private static readonly DayOfWeek[] HaftaIciGunleri =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday
    ];

    public static async Task HazirlaAsync(IServiceProvider serviceProvider)
    {
        var dbContext = serviceProvider.GetRequiredService<UygulamaDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var environment = serviceProvider.GetRequiredService<IHostEnvironment>();

        // Bekleyen migration varsa uygular; veritabanı hazırsa işlem yapmaz.
        await dbContext.Database.MigrateAsync();

        // Eksik rolleri sırayla oluşturur.
        foreach (var rolAdi in VarsayilanRoller)
        {
            if (await roleManager.RoleExistsAsync(rolAdi))
            {
                continue;
            }

            var rolSonuc = await roleManager.CreateAsync(new IdentityRole(rolAdi));
            if (!rolSonuc.Succeeded)
            {
                throw new InvalidOperationException(
                    $"'{rolAdi}' rolü oluşturulamadı: {HataMetniOlustur(rolSonuc)}");
            }
        }

        await KullaniciOlusturVeRolAtaAsync(userManager, AdminEposta, AdminSifre, "Admin");

        // Demo veriler yalnızca Development ortamında ve veritabanında henüz veri yoksa eklenir.
        if (environment.IsDevelopment())
        {
            await DemoVerisiniEkleAsync(dbContext, userManager);
        }
    }

    // Klinik ve hizmetlerin HasData kayıtlarına dokunmadan demo veteriner, sahip, hayvan, aşı ve randevu verisi ekler.
    private static async Task DemoVerisiniEkleAsync(
        UygulamaDbContext dbContext,
        UserManager<IdentityUser> userManager)
    {
        if (await dbContext.Veterinerler.AnyAsync() || await dbContext.HayvanSahipleri.AnyAsync())
        {
            return;
        }

        var klinik = await dbContext.Klinikler
            .OrderBy(k => k.Id)
            .FirstOrDefaultAsync();

        var hizmetler = await dbContext.Hizmetler
            .OrderBy(h => h.Id)
            .ToListAsync();

        if (klinik is null || hizmetler.Count == 0)
        {
            return;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var vet1Kullanici = await KullaniciOlusturVeRolAtaAsync(
                userManager,
                DemoVeteriner1Eposta,
                DemoSifre,
                "Veteriner");

            var vet2Kullanici = await KullaniciOlusturVeRolAtaAsync(
                userManager,
                DemoVeteriner2Eposta,
                DemoSifre,
                "Veteriner");

            var sahipKullanici = await KullaniciOlusturVeRolAtaAsync(
                userManager,
                DemoSahipEposta,
                DemoSifre,
                "HayvanSahibi");

            var vet1Hizmetleri = HizmetleriSec(hizmetler, [1, 2, 4]);
            var vet2Hizmetleri = HizmetleriSec(hizmetler, [1, 2, 3, 5]);

            var vet1 = new Veteriner
            {
                AdSoyad = "Dr. Ahmet Yılmaz",
                UzmanlikAlani = "İç Hastalıkları ve Genel Muayene",
                Telefon = "05321112233",
                Eposta = DemoVeteriner1Eposta,
                KlinikId = klinik.Id,
                IdentityUserId = vet1Kullanici.Id,
                Hizmetler = vet1Hizmetleri
            };

            var vet2 = new Veteriner
            {
                AdSoyad = "Dr. Zeynep Kaya",
                UzmanlikAlani = "Cerrahi ve Bakım",
                Telefon = "05334445566",
                Eposta = DemoVeteriner2Eposta,
                KlinikId = klinik.Id,
                IdentityUserId = vet2Kullanici.Id,
                Hizmetler = vet2Hizmetleri
            };

            dbContext.Veterinerler.AddRange(vet1, vet2);

            // İki veteriner için hafta içi 09:00-12:00 ve 13:00-17:00 müsaitlik dilimleri eklenir.
            foreach (var veteriner in new[] { vet1, vet2 })
            {
                foreach (var gun in HaftaIciGunleri)
                {
                    dbContext.VeterinerMusaitlikler.AddRange(
                        new VeterinerMusaitlik
                        {
                            Veteriner = veteriner,
                            Gun = gun,
                            BaslangicSaati = new TimeSpan(9, 0, 0),
                            BitisSaati = new TimeSpan(12, 0, 0)
                        },
                        new VeterinerMusaitlik
                        {
                            Veteriner = veteriner,
                            Gun = gun,
                            BaslangicSaati = new TimeSpan(13, 0, 0),
                            BitisSaati = new TimeSpan(17, 0, 0)
                        });
                }
            }

            var hayvanSahibi = new HayvanSahibi
            {
                AdSoyad = "Mehmet Demir",
                Telefon = "05447778899",
                Eposta = DemoSahipEposta,
                Adres = "Caferağa Mah. Moda Cad. No:45, Kadıköy, İstanbul",
                IdentityUserId = sahipKullanici.Id
            };

            dbContext.HayvanSahipleri.Add(hayvanSahibi);

            var pamuk = new EvcilHayvan
            {
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "British Shorthair",
                DogumTarihi = DateTime.Today.AddYears(-2),
                Kilo = 4.2m,
                HayvanSahibi = hayvanSahibi
            };

            var karabas = new EvcilHayvan
            {
                Ad = "Karabaş",
                Tur = "Köpek",
                Irk = "Golden Retriever",
                DogumTarihi = DateTime.Today.AddYears(-3),
                Kilo = 28.5m,
                HayvanSahibi = hayvanSahibi
            };

            dbContext.EvcilHayvanlar.AddRange(pamuk, karabas);

            dbContext.AsiKayitlari.AddRange(
                new AsiKaydi
                {
                    EvcilHayvan = pamuk,
                    AsiAdi = "Karma Aşı",
                    YapildigiTarih = DateTime.Today.AddMonths(-11),
                    SonrakiDozTarihi = DateTime.Today.AddDays(10),
                    Notlar = "Yıllık tekrar dozu yaklaşıyor."
                },
                new AsiKaydi
                {
                    EvcilHayvan = pamuk,
                    AsiAdi = "Kuduz Aşısı",
                    YapildigiTarih = DateTime.Today.AddMonths(-6),
                    SonrakiDozTarihi = DateTime.Today.AddMonths(6),
                    Notlar = "İlk kuduz aşısı sorunsuz tamamlandı."
                },
                new AsiKaydi
                {
                    EvcilHayvan = karabas,
                    AsiAdi = "İç ve Dış Parazit",
                    YapildigiTarih = DateTime.Today.AddMonths(-2),
                    SonrakiDozTarihi = DateTime.Today.AddMonths(1),
                    Notlar = "Rutin parazit koruması uygulandı."
                });

            var muayeneHizmeti = hizmetler.FirstOrDefault(h => h.Id == 1) ?? hizmetler[0];
            var randevuTarihi = DateTime.Today.AddDays(-7).AddHours(10);

            var tamamlananRandevu = new Randevu
            {
                EvcilHayvan = pamuk,
                Veteriner = vet1,
                HizmetId = muayeneHizmeti.Id,
                KlinikId = klinik.Id,
                RandevuTarihi = randevuTarihi,
                SureDakika = muayeneHizmeti.SureDakika,
                Ucret = muayeneHizmeti.Ucret,
                Durum = RandevuDurumu.Tamamlandi
            };

            var muayeneNotu = new MuayeneNotu
            {
                Randevu = tamamlananRandevu,
                Tani = "Genel sağlık kontrolü normal",
                TedaviVeAciklama = "Genel fiziksel muayene bulguları normal sınırlar içerisindedir. Mevcut beslenme düzenine devam edilmesi ve yaklaşan karma aşı dozunun zamanında yaptırılması önerildi.",
                OlusturulmaTarihi = randevuTarihi.AddMinutes(muayeneHizmeti.SureDakika)
            };

            dbContext.Randevular.Add(tamamlananRandevu);
            dbContext.MuayeneNotlari.Add(muayeneNotu);

            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // Mevcut kullanıcıyı e-posta veya kullanıcı adıyla arar; yoksa oluşturur, Identity şifre/rol sonuçlarını doğrular.
    private static async Task<IdentityUser> KullaniciOlusturVeRolAtaAsync(
        UserManager<IdentityUser> userManager,
        string eposta,
        string sifre,
        string rolAdi)
    {
        var kullanici = await userManager.FindByEmailAsync(eposta)
            ?? await userManager.FindByNameAsync(eposta);

        if (kullanici is null)
        {
            kullanici = new IdentityUser
            {
                UserName = eposta,
                Email = eposta,
                EmailConfirmed = true
            };

            var kullaniciSonuc = await userManager.CreateAsync(kullanici, sifre);
            if (!kullaniciSonuc.Succeeded)
            {
                throw new InvalidOperationException(
                    $"'{eposta}' hesabı oluşturulamadı: {HataMetniOlustur(kullaniciSonuc)}");
            }
        }

        if (!await userManager.IsInRoleAsync(kullanici, rolAdi))
        {
            var rolAtamaSonuc = await userManager.AddToRoleAsync(kullanici, rolAdi);
            if (!rolAtamaSonuc.Succeeded)
            {
                throw new InvalidOperationException(
                    $"'{eposta}' hesabına '{rolAdi}' rolü atanamadı: {HataMetniOlustur(rolAtamaSonuc)}");
            }
        }

        return kullanici;
    }

    private static List<Hizmet> HizmetleriSec(List<Hizmet> tumHizmetler, int[] hedefIdler)
    {
        var secilenler = tumHizmetler.Where(h => hedefIdler.Contains(h.Id)).ToList();
        return secilenler.Count > 0 ? secilenler : tumHizmetler;
    }

    private static string HataMetniOlustur(IdentityResult sonuc) =>
        string.Join("; ", sonuc.Errors.Select(h => $"{h.Code}: {h.Description}"));
}
