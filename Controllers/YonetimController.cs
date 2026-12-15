using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

// Admin kullanıcısının klinik özet istatistiklerini görüntülediği yönetim ana sayfasını sunar.
[Authorize(Roles = "Admin")]
public class YonetimController(IRandevuServisi randevuServisi) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var ozet = await randevuServisi.AdminYonetimOzetiniGetirAsync();
        return View(ozet);
    }
}
