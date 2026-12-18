using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.ViewComponents;

// Navbar sağ üst alanında role göre görünen kullanıcı adını ve açılır menüyü hazırlar.
public class KullaniciBilgisiViewComponent(UygulamaDbContext dbContext) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (HttpContext.User.Identity?.IsAuthenticated != true)
        {
            return Content(string.Empty);
        }

        var kullaniciId = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (HttpContext.User.IsInRole("Admin"))
        {
            return View(new KullaniciBilgisiViewModel
            {
                GorunenAd = "Yönetim Paneli",
                ProfilVarMi = false
            });
        }

        if (HttpContext.User.IsInRole("Veteriner"))
        {
            var adSoyad = string.IsNullOrWhiteSpace(kullaniciId)
                ? null
                : await dbContext.Veterinerler
                    .AsNoTracking()
                    .Where(v => v.IdentityUserId == kullaniciId)
                    .Select(v => v.AdSoyad)
                    .FirstOrDefaultAsync();

            var gorunenAd = string.IsNullOrWhiteSpace(adSoyad)
                ? (HttpContext.User.Identity?.Name ?? "Veteriner")
                : adSoyad.Trim();

            if (!gorunenAd.StartsWith("Dr.", StringComparison.OrdinalIgnoreCase))
            {
                gorunenAd = $"Dr. {gorunenAd}";
            }

            return View(new KullaniciBilgisiViewModel
            {
                GorunenAd = gorunenAd,
                ProfilVarMi = true
            });
        }

        if (HttpContext.User.IsInRole("HayvanSahibi"))
        {
            var adSoyad = string.IsNullOrWhiteSpace(kullaniciId)
                ? null
                : await dbContext.HayvanSahipleri
                    .AsNoTracking()
                    .Where(s => s.IdentityUserId == kullaniciId)
                    .Select(s => s.AdSoyad)
                    .FirstOrDefaultAsync();

            return View(new KullaniciBilgisiViewModel
            {
                GorunenAd = string.IsNullOrWhiteSpace(adSoyad)
                    ? (HttpContext.User.Identity?.Name ?? "Hesabım")
                    : adSoyad.Trim(),
                ProfilVarMi = true
            });
        }

        return View(new KullaniciBilgisiViewModel
        {
            GorunenAd = HttpContext.User.Identity?.Name ?? "Hesabım",
            ProfilVarMi = false
        });
    }
}
