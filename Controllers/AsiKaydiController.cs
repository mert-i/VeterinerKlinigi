using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Aşı kayıtlarını yönetir; HayvanSahibi kendi hayvanlarını yönetir, Veteriner yalnızca randevulu hayvanlara aşı ekleyebilir.
[Authorize(Roles = "HayvanSahibi,Veteriner")]
public class AsiKaydiController(
    UygulamaDbContext dbContext,
    UserManager<IdentityUser> userManager) : Controller
{
    // Detay sayfasından veya doğrudan açılan aşı listesini görüntüler.
    [HttpGet]
    public async Task<IActionResult> Index(int? evcilHayvanId)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        string? seciliHayvanAd = null;
        if (evcilHayvanId.HasValue)
        {
            if (!await KullaniciHayvanaErisimYetkiliMiAsync(evcilHayvanId.Value, kullaniciId))
            {
                return NotFound();
            }

            seciliHayvanAd = await dbContext.EvcilHayvanlar
                .AsNoTracking()
                .Where(e => e.Id == evcilHayvanId.Value)
                .Select(e => e.Ad)
                .FirstOrDefaultAsync();

            if (seciliHayvanAd is null)
            {
                return NotFound();
            }
        }

        var sorgu = dbContext.AsiKayitlari
            .AsNoTracking()
            .AsQueryable();

        if (evcilHayvanId.HasValue)
        {
            sorgu = sorgu.Where(a => a.EvcilHayvanId == evcilHayvanId.Value);
        }
        else
        {
            var sahipMi = User.IsInRole("HayvanSahibi");
            var veterinerMi = User.IsInRole("Veteriner");

            sorgu = sorgu.Where(a =>
                (sahipMi && a.EvcilHayvan.HayvanSahibi.IdentityUserId == kullaniciId) ||
                (veterinerMi && a.EvcilHayvan.Randevular.Any(r => r.Veteriner.IdentityUserId == kullaniciId)));
        }

        var asilar = await sorgu
            .OrderByDescending(a => a.YapildigiTarih)
            .ThenByDescending(a => a.Id)
            .Select(a => new AsiKaydiListeOgesiViewModel
            {
                Id = a.Id,
                EvcilHayvanId = a.EvcilHayvanId,
                EvcilHayvanAd = a.EvcilHayvan.Ad,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Notlar = a.Notlar
            })
            .ToListAsync();

        var hayvanSahibiMi = evcilHayvanId.HasValue
            ? await HayvanSahibiHayvanaSahipMiAsync(evcilHayvanId.Value, kullaniciId)
            : User.IsInRole("HayvanSahibi");

        var model = new AsiKaydiIndexViewModel
        {
            SeciliEvcilHayvanId = evcilHayvanId,
            SeciliEvcilHayvanAd = seciliHayvanAd,
            DuzenlemeYetkisiVarMi = hayvanSahibiMi,
            HayvanSahibiMi = User.IsInRole("HayvanSahibi"),
            Asilar = asilar
        };

        return View(model);
    }

    // HayvanSahibi kendi hayvanına, Veteriner ise randevusu olan hayvana aşı ekleyebilir.
    [HttpGet]
    public async Task<IActionResult> Ekle(int? evcilHayvanId)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        if (evcilHayvanId.HasValue)
        {
            if (!await KullaniciHayvanaErisimYetkiliMiAsync(evcilHayvanId.Value, kullaniciId))
            {
                return NotFound();
            }

            var hayvanAd = await dbContext.EvcilHayvanlar
                .AsNoTracking()
                .Where(e => e.Id == evcilHayvanId.Value)
                .Select(e => e.Ad)
                .FirstOrDefaultAsync();

            if (hayvanAd is null)
            {
                return NotFound();
            }

            return View(new AsiKaydiFormViewModel
            {
                EvcilHayvanId = evcilHayvanId.Value,
                EvcilHayvanAd = hayvanAd,
                HayvanSecimiKilitli = true,
                YapildigiTarih = DateTime.Today
            });
        }

        await HayvanSecimListesiniHazirlaAsync(kullaniciId);
        return View(new AsiKaydiFormViewModel
        {
            HayvanSecimiKilitli = false,
            YapildigiTarih = DateTime.Today
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiKaydiFormViewModel model)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        if (model.EvcilHayvanId is > 0 && !await KullaniciHayvanaErisimYetkiliMiAsync(model.EvcilHayvanId.Value, kullaniciId))
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await FormYardimciVerileriniHazirlaAsync(model, kullaniciId);
            return View(model);
        }

        var asiKaydi = new AsiKaydi
        {
            EvcilHayvanId = model.EvcilHayvanId!.Value,
            AsiAdi = model.AsiAdi.Trim(),
            YapildigiTarih = model.YapildigiTarih!.Value.Date,
            SonrakiDozTarihi = model.SonrakiDozTarihi?.Date,
            Notlar = string.IsNullOrWhiteSpace(model.Notlar) ? null : model.Notlar.Trim()
        };

        dbContext.AsiKayitlari.Add(asiKaydi);
        await dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = "Aşı kaydı başarıyla eklendi.";

        // Hayvan sahibi kendi hayvanının detayına, veteriner ise ilgili hayvanın aşı listesine yönlendirilir.
        if (await HayvanSahibiHayvanaSahipMiAsync(asiKaydi.EvcilHayvanId, kullaniciId))
        {
            return RedirectToAction("Detay", "EvcilHayvan", new { id = asiKaydi.EvcilHayvanId });
        }

        return RedirectToAction(nameof(Index), new { evcilHayvanId = asiKaydi.EvcilHayvanId });
    }

    // Yalnızca hayvan sahibi kendi hayvanına ait aşı kaydını düzenleyebilir.
    [Authorize(Roles = "HayvanSahibi")]
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var kayit = await dbContext.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.Id == id && a.EvcilHayvan.HayvanSahibi.IdentityUserId == kullaniciId)
            .Select(a => new AsiKaydiFormViewModel
            {
                Id = a.Id,
                EvcilHayvanId = a.EvcilHayvanId,
                EvcilHayvanAd = a.EvcilHayvan.Ad,
                HayvanSecimiKilitli = true,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Notlar = a.Notlar
            })
            .FirstOrDefaultAsync();

        if (kayit is null)
        {
            return NotFound();
        }

        return View(kayit);
    }

    [Authorize(Roles = "HayvanSahibi")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiKaydiFormViewModel model)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var asiKaydi = await dbContext.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan.HayvanSahibi.IdentityUserId == kullaniciId);

        if (asiKaydi is null)
        {
            return NotFound();
        }

        if (model.EvcilHayvanId.HasValue && model.EvcilHayvanId.Value != asiKaydi.EvcilHayvanId)
        {
            return NotFound();
        }

        model.Id = asiKaydi.Id;
        model.EvcilHayvanId = asiKaydi.EvcilHayvanId;
        model.EvcilHayvanAd = asiKaydi.EvcilHayvan.Ad;
        model.HayvanSecimiKilitli = true;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        asiKaydi.AsiAdi = model.AsiAdi.Trim();
        asiKaydi.YapildigiTarih = model.YapildigiTarih!.Value.Date;
        asiKaydi.SonrakiDozTarihi = model.SonrakiDozTarihi?.Date;
        asiKaydi.Notlar = string.IsNullOrWhiteSpace(model.Notlar) ? null : model.Notlar.Trim();

        await dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = "Aşı kaydı başarıyla güncellendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = asiKaydi.EvcilHayvanId });
    }

    // Yalnızca hayvan sahibi kendi hayvanına ait aşı kaydını silebilir.
    [Authorize(Roles = "HayvanSahibi")]
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var silModeli = await dbContext.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.Id == id && a.EvcilHayvan.HayvanSahibi.IdentityUserId == kullaniciId)
            .Select(a => new AsiKaydiSilViewModel
            {
                Id = a.Id,
                EvcilHayvanId = a.EvcilHayvanId,
                EvcilHayvanAd = a.EvcilHayvan.Ad,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Notlar = a.Notlar
            })
            .FirstOrDefaultAsync();

        if (silModeli is null)
        {
            return NotFound();
        }

        return View(silModeli);
    }

    [Authorize(Roles = "HayvanSahibi")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var asiKaydi = await dbContext.AsiKayitlari
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan.HayvanSahibi.IdentityUserId == kullaniciId);

        if (asiKaydi is null)
        {
            return NotFound();
        }

        var evcilHayvanId = asiKaydi.EvcilHayvanId;
        dbContext.AsiKayitlari.Remove(asiKaydi);
        await dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = "Aşı kaydı başarıyla silindi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = evcilHayvanId });
    }

    private async Task<bool> HayvanSahibiHayvanaSahipMiAsync(int evcilHayvanId, string kullaniciId)
    {
        if (!User.IsInRole("HayvanSahibi"))
        {
            return false;
        }

        return await dbContext.EvcilHayvanlar
            .AsNoTracking()
            .AnyAsync(e => e.Id == evcilHayvanId && e.HayvanSahibi.IdentityUserId == kullaniciId);
    }

    private async Task<bool> KullaniciHayvanaErisimYetkiliMiAsync(int evcilHayvanId, string kullaniciId)
    {
        if (await HayvanSahibiHayvanaSahipMiAsync(evcilHayvanId, kullaniciId))
        {
            return true;
        }

        if (User.IsInRole("Veteriner"))
        {
            return await dbContext.Randevular
                .AsNoTracking()
                .AnyAsync(r => r.EvcilHayvanId == evcilHayvanId && r.Veteriner.IdentityUserId == kullaniciId);
        }

        return false;
    }

    private async Task FormYardimciVerileriniHazirlaAsync(AsiKaydiFormViewModel model, string kullaniciId)
    {
        if (model.HayvanSecimiKilitli && model.EvcilHayvanId.HasValue)
        {
            model.EvcilHayvanAd = await dbContext.EvcilHayvanlar
                .AsNoTracking()
                .Where(e => e.Id == model.EvcilHayvanId.Value)
                .Select(e => e.Ad)
                .FirstOrDefaultAsync();
            return;
        }

        await HayvanSecimListesiniHazirlaAsync(kullaniciId, model.EvcilHayvanId);
    }

    private async Task HayvanSecimListesiniHazirlaAsync(string kullaniciId, int? seciliHayvanId = null)
    {
        var sahipMi = User.IsInRole("HayvanSahibi");
        var veterinerMi = User.IsInRole("Veteriner");

        var hayvanlar = await dbContext.EvcilHayvanlar
            .AsNoTracking()
            .Where(e =>
                (sahipMi && e.HayvanSahibi.IdentityUserId == kullaniciId) ||
                (veterinerMi && e.Randevular.Any(r => r.Veteriner.IdentityUserId == kullaniciId)))
            .OrderBy(e => e.Ad)
            .Select(e => new { e.Id, Gorunum = $"{e.Ad} ({e.Tur} - {e.Irk})" })
            .ToListAsync();

        ViewBag.EvcilHayvanlar = new SelectList(hayvanlar, "Id", "Gorunum", seciliHayvanId);
    }
}
