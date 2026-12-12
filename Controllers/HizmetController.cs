using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Hizmet CRUD işlemleri yalnızca Admin rolüne açık olacak.
[Authorize(Roles = "Admin")]
public class HizmetController(UygulamaDbContext dbContext) : Controller
{
    // Hizmetleri klinik ilişkisiyle birlikte listeler.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var hizmetler = await dbContext.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        return View(hizmetler);
    }

    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        await KlinikSecimListesiniHazirla();
        return View(new HizmetViewModel());
    }

    // Yeni hizmeti ViewModel doğrulamalarından geçirir ve kaydeder.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(HizmetViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await KlinikSecimListesiniHazirla(model.KlinikId);
            return View(model);
        }

        var hizmet = new Models.Hizmet
        {
            Ad = model.Ad.Trim(),
            Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim(),
            SureDakika = model.SureDakika!.Value,
            Ucret = model.Ucret!.Value,
            KlinikId = model.KlinikId!.Value
        };

        dbContext.Hizmetler.Add(hizmet);
        await dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = "Hizmet başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await dbContext.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet is null)
        {
            return NotFound();
        }

        var model = new HizmetViewModel
        {
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            KlinikId = hizmet.KlinikId
        };

        await KlinikSecimListesiniHazirla(hizmet.KlinikId);
        return View(model);
    }

    // Mevcut hizmeti entity yerine ViewModel üzerinden günceller.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HizmetViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await KlinikSecimListesiniHazirla(model.KlinikId);
            return View(model);
        }

        var hizmet = await dbContext.Hizmetler.FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null)
        {
            return NotFound();
        }

        hizmet.Ad = model.Ad.Trim();
        hizmet.Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim();
        hizmet.SureDakika = model.SureDakika!.Value;
        hizmet.Ucret = model.Ucret!.Value;
        hizmet.KlinikId = model.KlinikId!.Value;

        await dbContext.SaveChangesAsync();

        TempData["BasariMesaji"] = "Hizmet başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Silmeden önce kullanıcıya hizmet ve klinik bilgisini gösterir.
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await dbContext.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet is null)
        {
            return NotFound();
        }

        return View(hizmet);
    }

    // Bağlı kayıt varsa DbUpdateException yakalanarak kullanıcıya açıklayıcı mesaj gösterilir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hizmet = await dbContext.Hizmetler.FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null)
        {
            return NotFound();
        }

        dbContext.Hizmetler.Remove(hizmet);

        try
        {
            await dbContext.SaveChangesAsync();
            TempData["BasariMesaji"] = "Hizmet başarıyla silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["HataMesaji"] = "Bu kayda bağlı veriler olduğu için silinemez.";
        }

        return RedirectToAction(nameof(Index));
    }

    // Klinik seçim listesini aynı yardımcı metotta oluşturmak tekrarları önler.
    private async Task KlinikSecimListesiniHazirla(int? seciliKlinikId = null)
    {
        var klinikler = await dbContext.Klinikler
            .AsNoTracking()
            .OrderBy(k => k.Ad)
            .ToListAsync();

        ViewBag.KlinikId = new SelectList(klinikler, nameof(Models.Klinik.Id), nameof(Models.Klinik.Ad), seciliKlinikId);
    }
}
