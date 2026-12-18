using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

// Seçilen hizmet ve tarih için uygun veteriner ve saat dilimlerini herkese açık sunan REST API denetleyicisi.
[ApiController]
[Route("api/uygun-saatler")]
[AllowAnonymous]
public class UygunSaatlerApiController(IRandevuServisi randevuServisi) : ControllerBase
{
    // Belirtilen hizmet ve tarih (yyyy-MM-dd) için uygun saat dilimlerini döndürür.
    [HttpGet]
    public async Task<ActionResult<HizmetUygunlukDto>> Getir(
        [FromQuery] int? hizmetId,
        [FromQuery] string? tarih)
    {
        if (!hizmetId.HasValue || hizmetId.Value <= 0)
        {
            return BadRequest(new { mesaj = "Geçerli bir hizmetId parametresi zorunludur." });
        }

        if (string.IsNullOrWhiteSpace(tarih) ||
            !DateTime.TryParseExact(
                tarih.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var ayristirilmisTarih))
        {
            return BadRequest(new { mesaj = "Geçersiz veya eksik tarih. Tarih yyyy-MM-dd biçiminde olmalıdır." });
        }

        var sonuc = await randevuServisi.HizmetIcinUygunSaatleriGetirAsync(hizmetId.Value, ayristirilmisTarih);
        if (!sonuc.HizmetBulundu)
        {
            return NotFound(new { mesaj = sonuc.Mesaj ?? "Belirtilen hizmet bulunamadı." });
        }

        if (!sonuc.Basarili)
        {
            return BadRequest(new { mesaj = sonuc.Mesaj ?? "Uygun saatler sorgulanamadı." });
        }

        return Ok(sonuc);
    }
}
