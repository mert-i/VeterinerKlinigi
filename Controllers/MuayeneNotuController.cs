using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Veteriner hekimin kendi onaylı/tamamlanmış randevularına muayene notu yazmasını ve düzenlemesini yönetir.
[Authorize(Roles = "Veteriner")]
public class MuayeneNotuController(
    UserManager<IdentityUser> userManager,
    IRandevuServisi randevuServisi) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Yaz(int id)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var model = await randevuServisi.VeterinerMuayeneNotuFormGetirAsync(id, kullaniciId);
        if (model is null)
        {
            return NotFound();
        }

        if (model.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
        {
            TempData["HataMesaji"] = "Yalnızca 'Onaylandı' veya 'Tamamlandı' durumundaki randevular için muayene notu yazılabilir.";
            return RedirectToAction("Index", "VeterinerRandevu");
        }

        if (model.NotMevcutMu)
        {
            return RedirectToAction(nameof(Duzenle), new { id });
        }

        if (model.RandevuTarihi > DateTime.Now)
        {
            TempData["HataMesaji"] = "Randevu saati gelmeden muayene notu girilemez.";
            return RedirectToAction("Index", "VeterinerRandevu");
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Yaz(int id, MuayeneNotuFormViewModel model)
    {
        return await NotuKaydetAsync(id, model, duzenlemeMi: false);
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var model = await randevuServisi.VeterinerMuayeneNotuFormGetirAsync(id, kullaniciId);
        if (model is null)
        {
            return NotFound();
        }

        if (model.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
        {
            TempData["HataMesaji"] = "Yalnızca 'Onaylandı' veya 'Tamamlandı' durumundaki randevuların muayene notu görüntülenebilir.";
            return RedirectToAction("Index", "VeterinerRandevu");
        }

        if (!model.NotMevcutMu && model.Durum == RandevuDurumu.Onaylandi)
        {
            return RedirectToAction(nameof(Yaz), new { id });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, MuayeneNotuFormViewModel model)
    {
        return await NotuKaydetAsync(id, model, duzenlemeMi: true);
    }

    // Yaz ve Duzenle POST akışlarını tek noktada doğrular, kaydeder ve PRG yönlendirmesi yapar.
    private async Task<IActionResult> NotuKaydetAsync(int id, MuayeneNotuFormViewModel model, bool duzenlemeMi)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var mevcutBilgi = await randevuServisi.VeterinerMuayeneNotuFormGetirAsync(id, kullaniciId);
        if (mevcutBilgi is null)
        {
            return NotFound();
        }

        // Doğrulama hatasında sayfa yeniden gösterilirken salt okunur randevu bilgileri korunur.
        model.RandevuId = mevcutBilgi.RandevuId;
        model.RandevuTarihi = mevcutBilgi.RandevuTarihi;
        model.EvcilHayvanAd = mevcutBilgi.EvcilHayvanAd;
        model.EvcilHayvanTur = mevcutBilgi.EvcilHayvanTur;
        model.HayvanSahibiAdSoyad = mevcutBilgi.HayvanSahibiAdSoyad;
        model.HizmetAd = mevcutBilgi.HizmetAd;
        model.Durum = mevcutBilgi.Durum;
        model.OlusturulmaTarihi = mevcutBilgi.OlusturulmaTarihi;
        model.NotMevcutMu = mevcutBilgi.NotMevcutMu;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await randevuServisi.VeterinerMuayeneNotuKaydetAsync(id, kullaniciId, model);
        if (sonuc.KayitBulunamadi)
        {
            return NotFound();
        }

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji ?? "Muayene notu kaydedilemedi.");
            return View(model);
        }

        TempData["BasariMesaji"] = duzenlemeMi
            ? "Muayene notu başarıyla güncellendi."
            : "Muayene notu kaydedildi ve randevu tamamlandı.";

        return RedirectToAction("Index", "VeterinerRandevu");
    }
}
