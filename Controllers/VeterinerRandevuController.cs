using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

// Veteriner hekimin kendi randevularını görüntülemesini, onaylamasını ve reddetmesini yönetir.
[Authorize(Roles = "Veteriner")]
public class VeterinerRandevuController(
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

        var (veterinerBulundu, randevular) = await randevuServisi.VeterinerRandevulariniGetirAsync(kullaniciId);
        if (!veterinerBulundu)
        {
            TempData["HataMesaji"] = "Kullanıcı hesabınıza bağlı veteriner kaydı bulunamadı.";
        }

        return View(randevular);
    }

    // Yalnızca Bekliyor durumundaki kendi randevusunu Onaylandi durumuna geçirir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var sonuc = await randevuServisi.VeterinerRandevuDurumGuncelleAsync(id, kullaniciId, RandevuDurumu.Onaylandi);
        if (sonuc.KayitBulunamadi)
        {
            return NotFound();
        }

        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.HataMesaji;
            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] = "Randevu onaylandı.";
        return RedirectToAction(nameof(Index));
    }

    // Yalnızca Bekliyor durumundaki kendi randevusunu Reddedildi durumuna geçirir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var sonuc = await randevuServisi.VeterinerRandevuDurumGuncelleAsync(id, kullaniciId, RandevuDurumu.Reddedildi);
        if (sonuc.KayitBulunamadi)
        {
            return NotFound();
        }

        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.HataMesaji;
            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] = "Randevu reddedildi.";
        return RedirectToAction(nameof(Index));
    }

    // Bekliyor veya Onaylandi durumundaki kendi randevusunu IptalEdildi durumuna geçirir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var sonuc = await randevuServisi.VeterinerRandevuDurumGuncelleAsync(id, kullaniciId, RandevuDurumu.IptalEdildi);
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
}
