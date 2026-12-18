using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Hayvan sahibinin randevu listeleme, alma ve iptal işlemlerini yönetir.
[Authorize(Roles = "HayvanSahibi")]
public class RandevuController(
    UygulamaDbContext dbContext,
    UserManager<IdentityUser> userManager,
    IRandevuServisi randevuServisi) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var randevular = await randevuServisi.SahipRandevulariniGetirAsync(kullaniciId);
        return View(randevular);
    }

    [HttpGet]
    public async Task<IActionResult> Al()
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var model = new RandevuAlViewModel
        {
            Tarih = DateTime.Today
        };

        await FormListeleriniHazirlaAsync(kullaniciId, model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al(RandevuAlViewModel model)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await FormListeleriniHazirlaAsync(kullaniciId, model);
            return View(model);
        }

        var sonuc = await randevuServisi.RandevuOlusturAsync(kullaniciId, model);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Randevu oluşturulamadı.");
            await FormListeleriniHazirlaAsync(kullaniciId, model);
            return View(model);
        }

        TempData["BasariMesaji"] = "Randevu talebiniz başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    // Seçilen hizmeti verebilen veterinerleri JSON olarak döner.
    [HttpGet]
    public async Task<IActionResult> HizmetVeterinerleri(int hizmetId)
    {
        var veterinerler = await dbContext.Veterinerler
            .AsNoTracking()
            .Where(v => v.Aktif && v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .Select(v => new
            {
                id = v.Id,
                adSoyad = v.AdSoyad,
                uzmanlikAlani = v.UzmanlikAlani
            })
            .ToListAsync();

        return Json(veterinerler);
    }

    // Seçilen veteriner, tarih ve hizmet için uygun saat dilimlerini JSON olarak döner.
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int veterinerId, DateTime tarih, int hizmetId)
    {
        var dilimler = await randevuServisi.UygunSaatDilimleriniGetirAsync(veterinerId, tarih, hizmetId);
        return Json(dilimler.Select(d => new { deger = d.Deger, etiket = d.Etiket }));
    }

    // Hayvan sahibinin yalnızca kendi tamamlanmış randevusuna ait muayene notunu salt okunur gösterir.
    [HttpGet]
    public async Task<IActionResult> MuayeneNotu(int id)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var detay = await randevuServisi.SahipMuayeneNotuGetirAsync(id, kullaniciId);
        if (detay is null)
        {
            return NotFound();
        }

        if (detay.Durum != RandevuDurumu.Tamamlandi)
        {
            TempData["HataMesaji"] = "Yalnızca tamamlanmış randevuların muayene notu görüntülenebilir.";
            return RedirectToAction(nameof(Index));
        }

        return View(detay);
    }

    [HttpGet]
    public async Task<IActionResult> Iptal(int id)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var onayModeli = await randevuServisi.SahipRandevuOnayGetirAsync(id, kullaniciId);
        if (onayModeli is null)
        {
            return NotFound();
        }

        return View(onayModeli);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Iptal")]
    public async Task<IActionResult> IptalOnay(int id)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var sonuc = await randevuServisi.SahipRandevuIptalEtAsync(id, kullaniciId);
        if (sonuc.KayitBulunamadi)
        {
            return NotFound();
        }

        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.HataMesaji;
            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] = "Randevunuz başarıyla iptal edildi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task FormListeleriniHazirlaAsync(string kullaniciId, RandevuAlViewModel model)
    {
        var hayvanlar = await dbContext.EvcilHayvanlar
            .AsNoTracking()
            .Where(e => e.HayvanSahibi.IdentityUserId == kullaniciId)
            .OrderBy(e => e.Ad)
            .Select(e => new { e.Id, Gorunum = $"{e.Ad} ({e.Tur} - {e.Irk})" })
            .ToListAsync();

        var hizmetler = await dbContext.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .Select(h => new
            {
                h.Id,
                Gorunum = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:0.##} ₺)"
            })
            .ToListAsync();

        ViewBag.EvcilHayvanlar = new SelectList(hayvanlar, "Id", "Gorunum", model.EvcilHayvanId);
        ViewBag.Hizmetler = new SelectList(hizmetler, "Id", "Gorunum", model.HizmetId);

        if (model.HizmetId.HasValue)
        {
            var veterinerler = await dbContext.Veterinerler
                .AsNoTracking()
                .Where(v => v.Aktif && v.Hizmetler.Any(h => h.Id == model.HizmetId.Value))
                .OrderBy(v => v.AdSoyad)
                .Select(v => new { v.Id, Gorunum = $"{v.AdSoyad} ({v.UzmanlikAlani})" })
                .ToListAsync();

            ViewBag.Veterinerler = new SelectList(veterinerler, "Id", "Gorunum", model.VeterinerId);
        }
        else
        {
            ViewBag.Veterinerler = new SelectList(Enumerable.Empty<SelectListItem>());
        }

        if (model.VeterinerId.HasValue && model.Tarih.HasValue && model.HizmetId.HasValue)
        {
            var dilimler = await randevuServisi.UygunSaatDilimleriniGetirAsync(
                model.VeterinerId.Value,
                model.Tarih.Value,
                model.HizmetId.Value);

            ViewBag.UygunSaatler = dilimler;
        }
        else
        {
            ViewBag.UygunSaatler = Array.Empty<UygunSaatDilimiViewModel>();
        }
    }
}
