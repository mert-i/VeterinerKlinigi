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
    public async Task<IActionResult> Duzenle(int id)
    {
        var model = await randevuServisi.AdminRandevuDuzenleFormGetirAsync(id);
        if (model is null)
        {
            return NotFound();
        }

        if (model.MevcutDurum != RandevuDurumu.Bekliyor)
        {
            TempData["HataMesaji"] = "Yalnızca 'Bekliyor' durumundaki randevular düzenlenebilir.";
            return RedirectToAction(nameof(Index));
        }

        return View(model);
    }

    // Admin yalnızca Bekliyor veya Onaylandi randevuların tarih-saatini güncelleyebilir; kurallar serviste doğrulanır.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AdminRandevuDuzenleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var mevcut = await randevuServisi.AdminRandevuDuzenleFormGetirAsync(id);
            if (mevcut is null)
            {
                return NotFound();
            }

            mevcut.RandevuTarihi = model.RandevuTarihi;
            return View(mevcut);
        }

        var sonuc = await randevuServisi.RandevuGuncelleAsync(id, model.RandevuTarihi!.Value);
        if (sonuc.KayitBulunamadi)
        {
            return NotFound();
        }

        if (!sonuc.Basarili)
        {
            var mevcut = await randevuServisi.AdminRandevuDuzenleFormGetirAsync(id);
            if (mevcut is null)
            {
                return NotFound();
            }

            ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Randevu güncellenemedi.");
            mevcut.RandevuTarihi = model.RandevuTarihi;
            return View(mevcut);
        }

        TempData["BasariMesaji"] = "Randevu tarih ve saati başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Admin Bekliyor veya Onaylandi durumundaki randevuyu IptalEdildi durumuna geçirir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id)
    {
        var sonuc = await randevuServisi.AdminRandevuIptalEtAsync(id);
        if (sonuc.KayitBulunamadi)
        {
            return NotFound();
        }

        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.HataMesaji;
            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] = "Randevu iptal edildi.";
        return RedirectToAction(nameof(Index));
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

        DurumListesiniHazirla(seciliDurum);
    }

    private void DurumListesiniHazirla(RandevuDurumu? seciliDurum)
    {
        var durumlar = new[]
        {
            new { Deger = (int)RandevuDurumu.Bekliyor, Ad = "Bekliyor" },
            new { Deger = (int)RandevuDurumu.Onaylandi, Ad = "Onaylandı" },
            new { Deger = (int)RandevuDurumu.Reddedildi, Ad = "Reddedildi" },
            new { Deger = (int)RandevuDurumu.Tamamlandi, Ad = "Tamamlandı" },
            new { Deger = (int)RandevuDurumu.IptalEdildi, Ad = "İptal edildi" }
        };

        ViewBag.Durumlar = new SelectList(
            durumlar,
            "Deger",
            "Ad",
            seciliDurum.HasValue ? (int)seciliDurum.Value : null);
    }
}
