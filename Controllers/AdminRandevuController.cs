using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Admin kullanıcısının tüm randevuları filtrelemesini ve silmesini yönetir.
[Authorize(Roles = "Admin")]
public class AdminRandevuController(
    UygulamaDbContext dbContext,
    IRandevuServisi randevuServisi) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AdminRandevuIndexViewModel filtre)
    {
        var randevular = await randevuServisi.AdminRandevulariniGetirAsync(
            filtre.Durum,
            filtre.VeterinerId,
            filtre.BaslangicTarihi,
            filtre.BitisTarihi);

        filtre.Randevular = randevular;
        await FiltreListeleriniHazirlaAsync(filtre.VeterinerId, filtre.Durum);

        return View(filtre);
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var onayModeli = await randevuServisi.AdminRandevuOnayGetirAsync(id);
        if (onayModeli is null)
        {
            return NotFound();
        }

        return View(onayModeli);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await randevuServisi.AdminRandevuSilAsync(id);
        if (sonuc.KayitBulunamadi)
        {
            return NotFound();
        }

        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.HataMesaji;
            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] = "Randevu kaydı başarıyla silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task FiltreListeleriniHazirlaAsync(int? seciliVeterinerId, RandevuDurumu? seciliDurum)
    {
        var veterinerler = await dbContext.Veterinerler
            .AsNoTracking()
            .OrderBy(v => v.AdSoyad)
            .Select(v => new { v.Id, v.AdSoyad })
            .ToListAsync();

        ViewBag.Veterinerler = new SelectList(veterinerler, "Id", "AdSoyad", seciliVeterinerId);

        var durumlar = new[]
        {
            new { Deger = (int)RandevuDurumu.Bekliyor, Ad = "Bekliyor" },
            new { Deger = (int)RandevuDurumu.Onaylandi, Ad = "Onaylandı" },
            new { Deger = (int)RandevuDurumu.Reddedildi, Ad = "Reddedildi" },
            new { Deger = (int)RandevuDurumu.Tamamlandi, Ad = "Tamamlandı" }
        };

        ViewBag.Durumlar = new SelectList(
            durumlar,
            "Deger",
            "Ad",
            seciliDurum.HasValue ? (int)seciliDurum.Value : null);
    }
}
