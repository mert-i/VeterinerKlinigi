using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Veteriner müsaitlik yönetimi yalnızca Admin rolüne açık olacak.
[Authorize(Roles = "Admin")]
public class VeterinerMusaitlikController(UygulamaDbContext dbContext) : Controller
{
    // Seçilen veterinere ait kayıtlar; veterinerId yoksa ilk veteriner listelenir.
    [HttpGet]
    public async Task<IActionResult> Index(int? veterinerId)
    {
        var veterinerler = await dbContext.Veterinerler
            .AsNoTracking()
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        if (!veterinerId.HasValue && veterinerler.Count > 0)
        {
            veterinerId = veterinerler[0].Id;
        }

        // SQLite ORDER BY içinde TimeSpan desteklemediğinden sıralama bellek tarafında yapılır.
        var kayitlar = (await dbContext.VeterinerMusaitlikler
            .AsNoTracking()
            .Include(m => m.Veteriner)
            .Where(m => !veterinerId.HasValue || m.VeterinerId == veterinerId.Value)
            .ToListAsync())
            .OrderBy(m => m.Gun)
            .ThenBy(m => m.BaslangicSaati)
            .ToList();

        ViewBag.Veterinerler = new SelectList(veterinerler, nameof(Veteriner.Id), nameof(Veteriner.AdSoyad), veterinerId);
        ViewBag.VeterinerId = veterinerId;

        return View(kayitlar);
    }

    [HttpGet]
    public async Task<IActionResult> Ekle(int? veterinerId)
    {
        await SecimListeleriniHazirla(veterinerId);
        return View(new VeterinerMusaitlikViewModel { VeterinerId = veterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerMusaitlikViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await SecimListeleriniHazirla(model.VeterinerId);
            return View(model);
        }

        var gunKayitlari = await AyniGunMusaitlikKayitlariniGetirAsync(
            model.VeterinerId!.Value,
            model.Gun!.Value);

        if (gunKayitlari.Count > 0)
        {
            ModelState.AddModelError(string.Empty, "Bu gün için zaten bir müsaitlik kaydı var, mevcut kaydı düzenleyin.");
            await SecimListeleriniHazirla(model.VeterinerId);
            return View(model);
        }

        var cakisanKayit = SaatAraligiCakisiyorMu(
            gunKayitlari,
            model.BaslangicSaati!.Value,
            model.BitisSaati!.Value);

        if (cakisanKayit)
        {
            ModelState.AddModelError(string.Empty, "Bu veterinerin seçilen gününde saat aralıkları çakışıyor.");
            await SecimListeleriniHazirla(model.VeterinerId);
            return View(model);
        }

        dbContext.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
        {
            VeterinerId = model.VeterinerId!.Value,
            Gun = model.Gun!.Value,
            BaslangicSaati = model.BaslangicSaati!.Value,
            BitisSaati = model.BitisSaati!.Value
        });

        await dbContext.SaveChangesAsync();
        TempData["BasariMesaji"] = "Müsaitlik kaydı başarıyla eklendi.";
        return RedirectToAction(nameof(Index), new { veterinerId = model.VeterinerId });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await dbContext.VeterinerMusaitlikler
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (kayit is null)
        {
            return NotFound();
        }

        var model = new VeterinerMusaitlikViewModel
        {
            VeterinerId = kayit.VeterinerId,
            Gun = kayit.Gun,
            BaslangicSaati = kayit.BaslangicSaati,
            BitisSaati = kayit.BitisSaati
        };

        await SecimListeleriniHazirla(kayit.VeterinerId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerMusaitlikViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await SecimListeleriniHazirla(model.VeterinerId);
            return View(model);
        }

        var kayit = await dbContext.VeterinerMusaitlikler.FirstOrDefaultAsync(m => m.Id == id);
        if (kayit is null)
        {
            return NotFound();
        }

        var gunKayitlari = await AyniGunMusaitlikKayitlariniGetirAsync(
            model.VeterinerId!.Value,
            model.Gun!.Value,
            haricKayitId: id);

        if (gunKayitlari.Count > 0)
        {
            ModelState.AddModelError(string.Empty, "Bu gün için zaten bir müsaitlik kaydı var, mevcut kaydı düzenleyin.");
            await SecimListeleriniHazirla(model.VeterinerId);
            return View(model);
        }

        var cakisanKayit = SaatAraligiCakisiyorMu(
            gunKayitlari,
            model.BaslangicSaati!.Value,
            model.BitisSaati!.Value);

        if (cakisanKayit)
        {
            ModelState.AddModelError(string.Empty, "Bu veterinerin seçilen gününde saat aralıkları çakışıyor.");
            await SecimListeleriniHazirla(model.VeterinerId);
            return View(model);
        }

        kayit.VeterinerId = model.VeterinerId!.Value;
        kayit.Gun = model.Gun!.Value;
        kayit.BaslangicSaati = model.BaslangicSaati!.Value;
        kayit.BitisSaati = model.BitisSaati!.Value;

        await dbContext.SaveChangesAsync();
        TempData["BasariMesaji"] = "Müsaitlik kaydı başarıyla güncellendi.";
        return RedirectToAction(nameof(Index), new { veterinerId = kayit.VeterinerId });
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await dbContext.VeterinerMusaitlikler
            .AsNoTracking()
            .Include(m => m.Veteriner)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (kayit is null)
        {
            return NotFound();
        }

        return View(kayit);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        var kayit = await dbContext.VeterinerMusaitlikler.FirstOrDefaultAsync(m => m.Id == id);
        if (kayit is null)
        {
            return NotFound();
        }

        var veterinerId = kayit.VeterinerId;
        dbContext.VeterinerMusaitlikler.Remove(kayit);

        try
        {
            await dbContext.SaveChangesAsync();
            TempData["BasariMesaji"] = "Müsaitlik kaydı başarıyla silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["HataMesaji"] = "Bu kayda bağlı veriler olduğu için silinemez.";
        }

        return RedirectToAction(nameof(Index), new { veterinerId });
    }

    private async Task SecimListeleriniHazirla(int? veterinerId = null)
    {
        var veterinerler = await dbContext.Veterinerler.AsNoTracking().OrderBy(v => v.AdSoyad).ToListAsync();
        ViewBag.VeterinerId = new SelectList(veterinerler, nameof(Veteriner.Id), nameof(Veteriner.AdSoyad), veterinerId);

        ViewBag.Gunler = new SelectList(new[]
        {
            new { Deger = (int)DayOfWeek.Monday, Ad = "Pazartesi" },
            new { Deger = (int)DayOfWeek.Tuesday, Ad = "Salı" },
            new { Deger = (int)DayOfWeek.Wednesday, Ad = "Çarşamba" },
            new { Deger = (int)DayOfWeek.Thursday, Ad = "Perşembe" },
            new { Deger = (int)DayOfWeek.Friday, Ad = "Cuma" },
            new { Deger = (int)DayOfWeek.Saturday, Ad = "Cumartesi" },
            new { Deger = (int)DayOfWeek.Sunday, Ad = "Pazar" }
        }, "Deger", "Ad", veterinerId.HasValue ? null : null);
    }

    // SQLite TimeSpan karşılaştırmalarını SQL'e çeviremediği için ilgili gün kayıtları belleğe çekilir.
    private async Task<List<VeterinerMusaitlik>> AyniGunMusaitlikKayitlariniGetirAsync(
        int veterinerId,
        DayOfWeek gun,
        int? haricKayitId = null) =>
        await dbContext.VeterinerMusaitlikler
            .AsNoTracking()
            .Where(m => m.VeterinerId == veterinerId
                && m.Gun == gun
                && (!haricKayitId.HasValue || m.Id != haricKayitId.Value))
            .ToListAsync();

    // Saat aralığı çakışmasını bellek tarafında TimeSpan karşılaştırmasıyla denetler.
    private static bool SaatAraligiCakisiyorMu(
        IEnumerable<VeterinerMusaitlik> mevcutKayitlar,
        TimeSpan baslangicSaati,
        TimeSpan bitisSaati) =>
        mevcutKayitlar.Any(m => baslangicSaati < m.BitisSaati && bitisSaati > m.BaslangicSaati);
}
