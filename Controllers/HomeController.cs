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
}
