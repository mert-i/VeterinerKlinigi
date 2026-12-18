using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Kullanıcı kayıt, giriş, çıkış, şifre değiştirme ve yetkisiz erişim işlemlerini yönetir.
public class HesapController(
    UygulamaDbContext dbContext,
    UserManager<IdentityUser> userManager,
    SignInManager<IdentityUser> signInManager,
    RoleManager<IdentityRole> roleManager,
    ITelefonServisi telefonServisi) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Kayit(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return YerelYonlendirmeVeyaAnaSayfa(returnUrl);
        }

        ViewData["ReturnUrl"] = YerelUrlSec(returnUrl);
        return View(new KayitViewModel());
    }

    // Yeni hayvan sahibi hesabı ve bağlı HayvanSahibi kaydını tek transaction içinde oluşturur.
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = YerelUrlSec(returnUrl);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizeEposta = model.Eposta.Trim().ToLowerInvariant();
        if (await userManager.FindByEmailAsync(normalizeEposta) is not null)
        {
            ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta adresiyle zaten bir hesap bulunmaktadır.");
            return View(model);
        }

        if (await telefonServisi.TelefonBaskasindaKayitliMiAsync(model.Telefon))
        {
            ModelState.AddModelError(nameof(model.Telefon), "Bu telefon numarası başka bir hesapta kayıtlı.");
            return View(model);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        try
        {
            const string rolAdi = "HayvanSahibi";
            if (!await roleManager.RoleExistsAsync(rolAdi))
            {
                var rolSonuc = await roleManager.CreateAsync(new IdentityRole(rolAdi));
                if (!rolSonuc.Succeeded)
                {
                    IdentityHatalariniEkle(rolSonuc);
                    await transaction.RollbackAsync();
                    return View(model);
                }
            }

            var kullanici = new IdentityUser
            {
                UserName = normalizeEposta,
                Email = normalizeEposta,
                PhoneNumber = model.Telefon.Trim(),
                EmailConfirmed = true
            };

            var kullaniciSonuc = await userManager.CreateAsync(kullanici, model.Sifre);
            if (!kullaniciSonuc.Succeeded)
            {
                IdentityHatalariniEkle(kullaniciSonuc);
                await transaction.RollbackAsync();
                return View(model);
            }

            // Kayıt olan kullanıcıya yalnızca HayvanSahibi rolü atanır; rol seçimi yapılamaz.
            var rolAtamaSonuc = await userManager.AddToRoleAsync(kullanici, rolAdi);
            if (!rolAtamaSonuc.Succeeded)
            {
                IdentityHatalariniEkle(rolAtamaSonuc);
                await transaction.RollbackAsync();
                return View(model);
            }

            var hayvanSahibi = new HayvanSahibi
            {
                AdSoyad = model.AdSoyad.Trim(),
                Telefon = model.Telefon.Trim(),
                Eposta = normalizeEposta,
                Adres = string.IsNullOrWhiteSpace(model.Adres) ? string.Empty : model.Adres.Trim(),
                IdentityUserId = kullanici.Id
            };

            dbContext.HayvanSahipleri.Add(hayvanSahibi);
            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            await signInManager.SignInAsync(kullanici, isPersistent: false);
            TempData["BasariMesaji"] = "Kaydınız başarıyla oluşturuldu.";
            return YerelYonlendirmeVeyaAnaSayfa(returnUrl);
        }
        catch
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Kayıt işlemi sırasında bir hata oluştu. Lütfen tekrar deneyiniz.");
            return View(model);
        }
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return YerelYonlendirmeVeyaAnaSayfa(returnUrl);
        }

        return View(new GirisViewModel
        {
            ReturnUrl = YerelUrlSec(returnUrl)
        });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        var hedefUrl = model.ReturnUrl ?? returnUrl;
        model.ReturnUrl = YerelUrlSec(hedefUrl);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizeEposta = model.Eposta.Trim().ToLowerInvariant();
        var kullanici = await userManager.FindByEmailAsync(normalizeEposta)
            ?? await userManager.FindByNameAsync(normalizeEposta);

        if (kullanici is null)
        {
            ModelState.AddModelError(string.Empty, "E-posta adresi veya şifre hatalı.");
            return View(model);
        }

        var sonuc = await signInManager.PasswordSignInAsync(
            kullanici,
            model.Sifre,
            model.BeniHatirla,
            lockoutOnFailure: false);

        if (sonuc.Succeeded)
        {
            TempData["BasariMesaji"] = "Başarıyla giriş yaptınız.";
            return YerelYonlendirmeVeyaAnaSayfa(hedefUrl);
        }

        if (sonuc.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Hesabınız geçici olarak kilitlenmiştir.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "E-posta adresi veya şifre hatalı.");
        return View(model);
    }

    // Çıkış işlemi yalnızca POST isteği ve anti-forgery doğrulaması ile yapılır.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await signInManager.SignOutAsync();
        TempData["BasariMesaji"] = "Başarıyla çıkış yaptınız.";
        return RedirectToAction("Index", "Home");
    }

    // Admin dahil tüm oturum açmış kullanıcılar için ortak şifre değiştirme akışı.
    [Authorize]
    [HttpGet]
    public IActionResult SifreDegistir()
    {
        return View("~/Views/Profil/SifreDegistir.cshtml", new SifreDegistirViewModel());
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreDegistir(SifreDegistirViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("~/Views/Profil/SifreDegistir.cshtml", model);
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
            return View("~/Views/Profil/SifreDegistir.cshtml", model);
        }

        await signInManager.RefreshSignInAsync(kullanici);
        TempData["BasariMesaji"] = "Şifreniz başarıyla değiştirildi.";

        return User.IsInRole("Admin")
            ? RedirectToAction("Index", "Yonetim")
            : RedirectToAction("Index", "Profil");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ErisimEngellendi()
    {
        return View();
    }

    private string? YerelUrlSec(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? returnUrl
            : null;

    private IActionResult YerelYonlendirmeVeyaAnaSayfa(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    // Identity hata kodlarını Türkçe kullanıcı mesajlarına dönüştürür.
    private void IdentityHatalariniEkle(IdentityResult sonuc) =>
        IdentityHataCevirici.ModelStateHatalariniEkle(ModelState, sonuc);
}
