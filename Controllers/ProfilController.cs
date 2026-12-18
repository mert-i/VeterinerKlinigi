using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Veteriner ve HayvanSahibi kullanıcılarının yalnızca kendi profillerini ve şifrelerini yönetmesini sağlar.
[Authorize(Roles = "Veteriner,HayvanSahibi")]
public class ProfilController(
    UygulamaDbContext dbContext,
    UserManager<IdentityUser> userManager,
    SignInManager<IdentityUser> signInManager,
    ITelefonServisi telefonServisi) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        if (User.IsInRole("Veteriner"))
        {
            var veteriner = await dbContext.Veterinerler
                .AsNoTracking()
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.IdentityUserId == kullaniciId);

            if (veteriner is null)
            {
                return NotFound();
            }

            return View(new ProfilGoruntuleViewModel
            {
                VeterinerMi = true,
                RolEtiketi = "Veteriner",
                AdSoyad = veteriner.AdSoyad,
                Telefon = veteriner.Telefon,
                Eposta = veteriner.Eposta,
                UzmanlikAlani = veteriner.UzmanlikAlani,
                KlinikAd = veteriner.Klinik.Ad,
                Hizmetler = veteriner.Hizmetler.Select(h => h.Ad).OrderBy(ad => ad).ToList()
            });
        }

        var sahip = await dbContext.HayvanSahipleri
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.IdentityUserId == kullaniciId);

        if (sahip is null)
        {
            return NotFound();
        }

        return View(new ProfilGoruntuleViewModel
        {
            VeterinerMi = false,
            RolEtiketi = "Hayvan Sahibi",
            AdSoyad = sahip.AdSoyad,
            Telefon = sahip.Telefon,
            Eposta = sahip.Eposta,
            Adres = sahip.Adres
        });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle()
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        if (User.IsInRole("Veteriner"))
        {
            var veteriner = await dbContext.Veterinerler
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.IdentityUserId == kullaniciId);

            if (veteriner is null)
            {
                return NotFound();
            }

            return View(new ProfilDuzenleViewModel
            {
                VeterinerMi = true,
                Eposta = veteriner.Eposta,
                AdSoyad = veteriner.AdSoyad,
                Telefon = veteriner.Telefon,
                UzmanlikAlani = veteriner.UzmanlikAlani
            });
        }

        var sahip = await dbContext.HayvanSahipleri
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.IdentityUserId == kullaniciId);

        if (sahip is null)
        {
            return NotFound();
        }

        return View(new ProfilDuzenleViewModel
        {
            VeterinerMi = false,
            Eposta = sahip.Eposta,
            AdSoyad = sahip.AdSoyad,
            Telefon = sahip.Telefon,
            Adres = sahip.Adres
        });
    }

    // Yalnızca oturum açmış kullanıcının kendi profil alanlarını günceller; e-posta değiştirilemez.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(ProfilDuzenleViewModel model)
    {
        var kullaniciId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return NotFound();
        }

        var veterinerMi = User.IsInRole("Veteriner");
        model.VeterinerMi = veterinerMi;

        if (veterinerMi)
        {
            var veteriner = await dbContext.Veterinerler
                .FirstOrDefaultAsync(v => v.IdentityUserId == kullaniciId);

            if (veteriner is null)
            {
                return NotFound();
            }

            model.Eposta = veteriner.Eposta;

            if (string.IsNullOrWhiteSpace(model.UzmanlikAlani))
            {
                ModelState.AddModelError(nameof(model.UzmanlikAlani), "Uzmanlık alanı zorunludur.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await telefonServisi.TelefonBaskasindaKayitliMiAsync(model.Telefon, haricVeterinerId: veteriner.Id))
            {
                ModelState.AddModelError(nameof(model.Telefon), "Bu telefon numarası başka bir hesapta kayıtlı.");
                return View(model);
            }

            veteriner.AdSoyad = model.AdSoyad.Trim();
            veteriner.Telefon = model.Telefon.Trim();
            veteriner.UzmanlikAlani = model.UzmanlikAlani!.Trim();

            var kullanici = await userManager.FindByIdAsync(kullaniciId);
            if (kullanici is not null)
            {
                kullanici.PhoneNumber = veteriner.Telefon;
                await userManager.UpdateAsync(kullanici);
            }

            await dbContext.SaveChangesAsync();
            TempData["BasariMesaji"] = "Profil bilgileriniz başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        var sahip = await dbContext.HayvanSahipleri
            .FirstOrDefaultAsync(s => s.IdentityUserId == kullaniciId);

        if (sahip is null)
        {
            return NotFound();
        }

        model.Eposta = sahip.Eposta;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await telefonServisi.TelefonBaskasindaKayitliMiAsync(model.Telefon, haricHayvanSahibiId: sahip.Id))
        {
            ModelState.AddModelError(nameof(model.Telefon), "Bu telefon numarası başka bir hesapta kayıtlı.");
            return View(model);
        }

        sahip.AdSoyad = model.AdSoyad.Trim();
        sahip.Telefon = model.Telefon.Trim();
        sahip.Adres = string.IsNullOrWhiteSpace(model.Adres) ? string.Empty : model.Adres.Trim();

        var sahipKullanici = await userManager.FindByIdAsync(kullaniciId);
        if (sahipKullanici is not null)
        {
            sahipKullanici.PhoneNumber = sahip.Telefon;
            await userManager.UpdateAsync(sahipKullanici);
        }

        await dbContext.SaveChangesAsync();
        TempData["BasariMesaji"] = "Profil bilgileriniz başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult SifreDegistir()
    {
        return View(new SifreDegistirViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreDegistir(SifreDegistirViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kullanici = await userManager.GetUserAsync(User);
        if (kullanici is null)
        {
            return NotFound();
        }

        var sonuc = await userManager.ChangePasswordAsync(kullanici, model.MevcutSifre, model.YeniSifre);
        if (!sonuc.Succeeded)
        {
            IdentityHataCevirici.ModelStateHatalariniEkle(ModelState, sonuc);
            return View(model);
        }

        await signInManager.RefreshSignInAsync(kullanici);
        TempData["BasariMesaji"] = "Şifreniz başarıyla değiştirildi.";
        return RedirectToAction(nameof(Index));
    }
}
