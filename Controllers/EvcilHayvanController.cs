using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Evcil hayvan CRUD ve detay işlemleri yalnızca giriş yapan hayvan sahibinin kendi kayıtları için çalışır.
[Authorize(Roles = "HayvanSahibi")]
public class EvcilHayvanController(
    UygulamaDbContext dbContext,
    UserManager<IdentityUser> userManager,
    IWebHostEnvironment webHostEnvironment) : Controller
{
    private const long MaksimumDosyaBoyutuByte = 2 * 1024 * 1024;
    private static readonly string[] IzinVerilenUzantilar = [".jpg", ".jpeg", ".png"];
    private static readonly byte[] PngBaslik = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpgBaslik = [0xFF, 0xD8, 0xFF];

    // Giriş yapan hayvan sahibine ait evcil hayvanları listeler.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var sahip = await GirisYapanSahibiGetirAsync();
        if (sahip is null)
        {
            TempData["HataMesaji"] = "Kullanıcı hesabınıza bağlı hayvan sahibi kaydı bulunamadı.";
            return View(new List<EvcilHayvanListeOgesiViewModel>());
        }

        var bugun = DateTime.Today;
        var onBesGunSonra = bugun.AddDays(15);

        var hayvanVerileri = await dbContext.EvcilHayvanlar
            .AsNoTracking()
            .Where(e => e.HayvanSahibiId == sahip.Id)
            .OrderBy(e => e.Ad)
            .Select(e => new
            {
                e.Id,
                e.Ad,
                e.Tur,
                e.Irk,
                e.DogumTarihi,
                e.Kilo,
                e.FotografYolu,
                AsiSayisi = e.AsiKayitlari.Count,
                YaklasanAsiSayisi = e.AsiKayitlari.Count(a =>
                    a.SonrakiDozTarihi != null &&
                    a.SonrakiDozTarihi >= bugun &&
                    a.SonrakiDozTarihi < onBesGunSonra),
                RandevuSayisi = e.Randevular.Count
            })
            .ToListAsync();

        var hayvanlar = hayvanVerileri
            .Select(e => new EvcilHayvanListeOgesiViewModel
            {
                Id = e.Id,
                Ad = e.Ad,
                Tur = e.Tur,
                Irk = e.Irk,
                Yas = YasHesaplayici.YasHesapla(e.DogumTarihi),
                Kilo = e.Kilo,
                FotografYolu = e.FotografYolu,
                AsiSayisi = e.AsiSayisi,
                YaklasanAsiSayisi = e.YaklasanAsiSayisi,
                RandevuSayisi = e.RandevuSayisi
            })
            .ToList();

        return View(hayvanlar);
    }

    // Hayvanın profil bilgilerini ve aşı tablosunu görüntüler; başkasının kaydıysa NotFound döner.
    [HttpGet]
    public async Task<IActionResult> Detay(int id)
    {
        var sahip = await GirisYapanSahibiGetirAsync();
        if (sahip is null)
        {
            return NotFound();
        }

        var hayvanVerisi = await dbContext.EvcilHayvanlar
            .AsNoTracking()
            .Where(e => e.Id == id && e.HayvanSahibiId == sahip.Id)
            .Select(e => new
            {
                e.Id,
                e.Ad,
                e.Tur,
                e.Irk,
                e.DogumTarihi,
                e.Kilo,
                e.FotografYolu,
                RandevuSayisi = e.Randevular.Count
            })
            .FirstOrDefaultAsync();

        if (hayvanVerisi is null)
        {
            return NotFound();
        }

        var detay = new EvcilHayvanDetayViewModel
        {
            Id = hayvanVerisi.Id,
            Ad = hayvanVerisi.Ad,
            Tur = hayvanVerisi.Tur,
            Irk = hayvanVerisi.Irk,
            Yas = YasHesaplayici.YasHesapla(hayvanVerisi.DogumTarihi),
            Kilo = hayvanVerisi.Kilo,
            FotografYolu = hayvanVerisi.FotografYolu,
            RandevuSayisi = hayvanVerisi.RandevuSayisi
        };

        // SQLite'da iç içe sıralı alt koleksiyon projeksiyonu APPLY hatası üretebildiği için aşılar ve muayene geçmişi ayrı sorgulanır.
        detay.Asilar = await dbContext.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.EvcilHayvanId == id)
            .OrderByDescending(a => a.YapildigiTarih)
            .ThenByDescending(a => a.Id)
            .Select(a => new AsiKaydiListeOgesiViewModel
            {
                Id = a.Id,
                EvcilHayvanId = a.EvcilHayvanId,
                EvcilHayvanAd = detay.Ad,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Notlar = a.Notlar
            })
            .ToListAsync();

        detay.MuayeneGecmisi = await dbContext.Randevular
            .AsNoTracking()
            .Where(r => r.EvcilHayvanId == id && (r.Durum == RandevuDurumu.Tamamlandi || r.MuayeneNotu != null))
            .OrderByDescending(r => r.RandevuTarihi)
            .ThenByDescending(r => r.Id)
            .Select(r => new MuayeneGecmisiOgesiViewModel
            {
                RandevuId = r.Id,
                RandevuTarihi = r.RandevuTarihi,
                HizmetAd = r.Hizmet.Ad,
                VeterinerAdSoyad = r.Veteriner.AdSoyad,
                Tani = r.MuayeneNotu != null ? r.MuayeneNotu.Tani : "-",
                NotMevcutMu = r.MuayeneNotu != null
            })
            .ToListAsync();

        return View(detay);
    }

    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        var sahip = await GirisYapanSahibiGetirAsync();
        if (sahip is null)
        {
            return NotFound();
        }

        return View(new EvcilHayvanFormViewModel());
    }

    // Yeni evcil hayvan kaydını doğrular, isteğe bağlı fotoğrafı kaydeder ve sahibe bağlar.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvanFormViewModel model)
    {
        var sahip = await GirisYapanSahibiGetirAsync();
        if (sahip is null)
        {
            return NotFound();
        }

        if (model.FotografDosyasi is not null)
        {
            FotografiDogrula(model.FotografDosyasi);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? fotografYolu = null;
        if (model.FotografDosyasi is not null)
        {
            fotografYolu = await FotografiKaydetAsync(model.FotografDosyasi);
        }

        var hayvan = new EvcilHayvan
        {
            Ad = model.Ad.Trim(),
            Tur = model.Tur.Trim(),
            Irk = model.Irk.Trim(),
            DogumTarihi = DateTime.Today.AddYears(-model.Yas!.Value),
            Kilo = model.Kilo!.Value,
            FotografYolu = fotografYolu,
            HayvanSahibiId = sahip.Id
        };

        try
        {
            dbContext.EvcilHayvanlar.Add(hayvan);
            await dbContext.SaveChangesAsync();
        }
        catch
        {
            // Veritabanı kaydı başarısız olursa diske yazılan dosya sahipsiz bırakılmaz.
            FotografDosyasiniSil(fotografYolu);
            throw;
        }

        TempData["BasariMesaji"] = "Evcil hayvan kaydı başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var sahip = await GirisYapanSahibiGetirAsync();
        if (sahip is null)
        {
            return NotFound();
        }

        var hayvan = await dbContext.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id && e.HayvanSahibiId == sahip.Id);

        if (hayvan is null)
        {
            return NotFound();
        }

        var model = new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            Yas = YasHesaplayici.YasHesapla(hayvan.DogumTarihi),
            Kilo = hayvan.Kilo,
            MevcutFotografYolu = hayvan.FotografYolu
        };

        return View(model);
    }

    // Sahiplik doğrulaması sonrası evcil hayvan bilgilerini ve varsa yeni fotoğrafı günceller.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormViewModel model)
    {
        var sahip = await GirisYapanSahibiGetirAsync();
        if (sahip is null)
        {
            return NotFound();
        }

        var hayvan = await dbContext.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.Id == id && e.HayvanSahibiId == sahip.Id);

        if (hayvan is null)
        {
            return NotFound();
        }

        model.Id = hayvan.Id;
        model.MevcutFotografYolu = hayvan.FotografYolu;

        if (model.FotografDosyasi is not null)
        {
            FotografiDogrula(model.FotografDosyasi);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? yeniFotografYolu = null;
        var eskiFotografYolu = hayvan.FotografYolu;

        if (model.FotografDosyasi is not null)
        {
            yeniFotografYolu = await FotografiKaydetAsync(model.FotografDosyasi);
            hayvan.FotografYolu = yeniFotografYolu;
        }

        hayvan.Ad = model.Ad.Trim();
        hayvan.Tur = model.Tur.Trim();
        hayvan.Irk = model.Irk.Trim();
        // Kullanıcı yaşı değiştirmediyse mevcut doğum tarihi aynen korunur.
        var mevcutYas = YasHesaplayici.YasHesapla(hayvan.DogumTarihi);
        if (model.Yas!.Value != mevcutYas)
        {
            hayvan.DogumTarihi = DateTime.Today.AddYears(-model.Yas.Value);
        }
        hayvan.Kilo = model.Kilo!.Value;

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch
        {
            FotografDosyasiniSil(yeniFotografYolu);
            throw;
        }

        if (yeniFotografYolu is not null)
        {
            FotografDosyasiniSil(eskiFotografYolu);
        }

        TempData["BasariMesaji"] = "Evcil hayvan bilgileri başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Silme işleminden önce kullanıcıya onay ekranı gösterir.
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var sahip = await GirisYapanSahibiGetirAsync();
        if (sahip is null)
        {
            return NotFound();
        }

        var hayvanVerisi = await dbContext.EvcilHayvanlar
            .AsNoTracking()
            .Where(e => e.Id == id && e.HayvanSahibiId == sahip.Id)
            .Select(e => new
            {
                e.Id,
                e.Ad,
                e.Tur,
                e.Irk,
                e.DogumTarihi,
                e.Kilo,
                e.FotografYolu,
                RandevusuVarMi = e.Randevular.Any()
            })
            .FirstOrDefaultAsync();

        if (hayvanVerisi is null)
        {
            return NotFound();
        }

        var silModeli = new EvcilHayvanSilViewModel
        {
            Id = hayvanVerisi.Id,
            Ad = hayvanVerisi.Ad,
            Tur = hayvanVerisi.Tur,
            Irk = hayvanVerisi.Irk,
            Yas = YasHesaplayici.YasHesapla(hayvanVerisi.DogumTarihi),
            Kilo = hayvanVerisi.Kilo,
            FotografYolu = hayvanVerisi.FotografYolu,
            RandevusuVarMi = hayvanVerisi.RandevusuVarMi
        };

        return View(silModeli);
    }

    // Randevusu olmayan evcil hayvanı POST isteğiyle kalıcı olarak siler.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sahip = await GirisYapanSahibiGetirAsync();
        if (sahip is null)
        {
            return NotFound();
        }

        var hayvan = await dbContext.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.Id == id && e.HayvanSahibiId == sahip.Id);

        if (hayvan is null)
        {
            return NotFound();
        }

        // Randevusu bulunan hayvan veri bütünlüğü gereği silinemez.
        var randevusuVar = await dbContext.Randevular
            .AsNoTracking()
            .AnyAsync(r => r.EvcilHayvanId == id);

        if (randevusuVar)
        {
            TempData["HataMesaji"] = "Randevusu bulunan evcil hayvan silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var fotografYolu = hayvan.FotografYolu;
        dbContext.EvcilHayvanlar.Remove(hayvan);

        try
        {
            await dbContext.SaveChangesAsync();
            FotografDosyasiniSil(fotografYolu);
            TempData["BasariMesaji"] = "Evcil hayvan kaydı başarıyla silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["HataMesaji"] = "Bu evcil hayvana bağlı kayıtlar bulunduğu için silinemez.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<HayvanSahibi?> GirisYapanSahibiGetirAsync()
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return null;
        }

        return await dbContext.HayvanSahipleri
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.IdentityUserId == kullaniciId);
    }

    // Dosya boyutunu, uzantısını ve içerik başlığını (magic bytes) birlikte doğrular.
    private void FotografiDogrula(IFormFile dosya)
    {
        if (dosya.Length == 0)
        {
            ModelState.AddModelError(nameof(EvcilHayvanFormViewModel.FotografDosyasi), "Boş dosya yüklenemez.");
            return;
        }

        if (dosya.Length > MaksimumDosyaBoyutuByte)
        {
            ModelState.AddModelError(nameof(EvcilHayvanFormViewModel.FotografDosyasi), "Fotoğraf boyutu en fazla 2 MB olabilir.");
            return;
        }

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinVerilenUzantilar.Contains(uzanti))
        {
            ModelState.AddModelError(nameof(EvcilHayvanFormViewModel.FotografDosyasi), "Yalnızca JPG veya PNG formatında fotoğraf yükleyebilirsiniz.");
            return;
        }

        Span<byte> baslik = stackalloc byte[8];
        using var akis = dosya.OpenReadStream();
        var okunanByte = akis.Read(baslik);

        var gecerliIcerik = uzanti switch
        {
            ".png" => okunanByte >= PngBaslik.Length && baslik[..PngBaslik.Length].SequenceEqual(PngBaslik),
            ".jpg" or ".jpeg" => okunanByte >= JpgBaslik.Length && baslik[..JpgBaslik.Length].SequenceEqual(JpgBaslik),
            _ => false
        };

        if (!gecerliIcerik)
        {
            ModelState.AddModelError(nameof(EvcilHayvanFormViewModel.FotografDosyasi), "Dosya içeriği seçilen JPG/PNG uzantısı ile uyuşmuyor.");
        }
    }

    private async Task<string> FotografiKaydetAsync(IFormFile dosya)
    {
        var webKoku = webHostEnvironment.WebRootPath ?? Path.Combine(webHostEnvironment.ContentRootPath, "wwwroot");
        var yuklemeKlasoru = Path.Combine(webKoku, "uploads", "hayvanlar");
        Directory.CreateDirectory(yuklemeKlasoru);

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        var rastgeleAd = $"{Guid.NewGuid():N}{uzanti}";
        var tamYol = Path.Combine(yuklemeKlasoru, rastgeleAd);

        await using var dosyaAkisi = new FileStream(tamYol, FileMode.CreateNew);
        await dosya.CopyToAsync(dosyaAkisi);

        return $"/uploads/hayvanlar/{rastgeleAd}";
    }

    private void FotografDosyasiniSil(string? fotografYolu)
    {
        if (string.IsNullOrWhiteSpace(fotografYolu))
        {
            return;
        }

        var webKoku = webHostEnvironment.WebRootPath ?? Path.Combine(webHostEnvironment.ContentRootPath, "wwwroot");
        var yuklemeKoku = Path.GetFullPath(Path.Combine(webKoku, "uploads", "hayvanlar"));
        var goreceliYol = fotografYolu.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var tamYol = Path.GetFullPath(Path.Combine(webKoku, goreceliYol));

        if (tamYol.StartsWith(yuklemeKoku + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            && System.IO.File.Exists(tamYol))
        {
            System.IO.File.Delete(tamYol);
        }
    }
}
