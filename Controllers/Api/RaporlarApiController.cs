using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers.Api;

// Yalnızca Admin rolüne açık klinik raporlama REST API denetleyicisi.
[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = "Admin")]
public class RaporlarApiController(UygulamaDbContext dbContext) : ControllerBase
{
    // Tamamlanan randevuları hizmet türüne göre gruplayarak randevu sayısı ve toplam ciro özetini döndürür.
    [HttpGet("hizmet-ozeti")]
    public async Task<ActionResult<List<HizmetOzetRaporDto>>> HizmetOzeti()
    {
        // SQLite decimal Sum işlemini veritabanında desteklemediği için gerekli sütunlar çekilip bellekte gruplanır.
        var tamamlananRandevular = await dbContext.Randevular
            .AsNoTracking()
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi)
            .Select(r => new
            {
                r.HizmetId,
                HizmetAd = r.Hizmet.Ad,
                r.Ucret
            })
            .ToListAsync();

        var ozet = tamamlananRandevular
            .GroupBy(r => new { r.HizmetId, r.HizmetAd })
            .Select(g => new HizmetOzetRaporDto
            {
                HizmetId = g.Key.HizmetId,
                HizmetAd = g.Key.HizmetAd,
                RandevuSayisi = g.Count(),
                ToplamCiro = g.Sum(x => x.Ucret)
            })
            .OrderByDescending(x => x.ToplamCiro)
            .ThenBy(x => x.HizmetAd)
            .ToList();

        return Ok(ozet);
    }
}
