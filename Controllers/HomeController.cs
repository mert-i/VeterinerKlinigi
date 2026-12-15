using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Ziyaretçilere ve giriş yapmış kullanıcılara açık ana sayfa denetleyicisi.
public class HomeController(UygulamaDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var klinik = await dbContext.Klinikler
            .AsNoTracking()
            .OrderBy(k => k.Id)
            .FirstOrDefaultAsync();

        var hizmetler = await dbContext.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .ToListAsync();

        var model = new AnaSayfaViewModel
        {
            KlinikAd = klinik?.Ad ?? "Veteriner Kliniği",
            Adres = klinik?.Adres,
            Telefon = klinik?.Telefon,
            AcilisSaati = klinik?.AcilisSaati,
            KapanisSaati = klinik?.KapanisSaati,
            Hizmetler = hizmetler
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // 404 ve 403 gibi HTTP durum kodları için Türkçe bilgilendirme sayfası gösterir.
    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult DurumKodu(int? kod)
    {
        var model = kod switch
        {
            404 => new DurumKoduViewModel
            {
                Kod = 404,
                Baslik = "Sayfa Bulunamadı (404)",
                Aciklama = "Aradığınız sayfa veya kayıt bulunamadı. Adres değişmiş ya da kayıt silinmiş olabilir."
            },
            403 => new DurumKoduViewModel
            {
                Kod = 403,
                Baslik = "Erişim Engellendi (403)",
                Aciklama = "Bu sayfayı görüntülemek veya bu işlemi gerçekleştirmek için yetkiniz bulunmamaktadır."
            },
            _ => new DurumKoduViewModel
            {
                Kod = kod,
                Baslik = kod.HasValue ? $"Bir Sorun Oluştu ({kod.Value})" : "Bir Sorun Oluştu",
                Aciklama = "İsteğiniz işlenirken beklenmeyen bir durumla karşılaşıldı."
            }
        };

        return View(model);
    }
}
