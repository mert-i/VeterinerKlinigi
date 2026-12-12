using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Klinik yönetimi yalnızca Admin rolüne açık olacak.
[Authorize(Roles = "Admin")]
public class KlinikController(UygulamaDbContext dbContext) : Controller
{
    // Tek klinik kaydının bilgilerini gösterir.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var klinik = await dbContext.Klinikler
            .AsNoTracking()
            .FirstOrDefaultAsync();

        if (klinik is null)
        {
            return NotFound("Klinik kaydı bulunamadı.");
        }

        return View(klinik);
    }

    // Düzenleme formunu mevcut tek klinik kaydıyla doldurur.
    [HttpGet]
    public async Task<IActionResult> Duzenle()
    {
        var klinik = await dbContext.Klinikler
            .AsNoTracking()
            .FirstOrDefaultAsync();

        if (klinik is null)
        {
            return NotFound("Klinik kaydı bulunamadı.");
        }

        var model = new KlinikDuzenleViewModel
        {
            Ad = klinik.Ad,
            Adres = klinik.Adres,
            Telefon = klinik.Telefon,
            AcilisSaati = klinik.AcilisSaati,
            KapanisSaati = klinik.KapanisSaati
        };

        return View(model);
    }

    // Klinik bilgilerini entity yerine ViewModel üzerinden günceller.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(KlinikDuzenleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var klinik = await dbContext.Klinikler.FirstOrDefaultAsync();
        if (klinik is null)
        {
            return NotFound("Klinik kaydı bulunamadı.");
        }

        klinik.Ad = model.Ad.Trim();
        klinik.Adres = model.Adres.Trim();
        klinik.Telefon = model.Telefon.Trim();
        klinik.AcilisSaati = model.AcilisSaati!.Value;
        klinik.KapanisSaati = model.KapanisSaati!.Value;

        await dbContext.SaveChangesAsync();
        TempData["BasariMesaji"] = "Klinik bilgileri başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
