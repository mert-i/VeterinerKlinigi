using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers.Api;

// Hizmet bilgilerini herkese açık olarak sunan REST API denetleyicisi.
[ApiController]
[Route("api/hizmetler")]
[AllowAnonymous]
public class HizmetlerApiController(UygulamaDbContext dbContext) : ControllerBase
{
    // Tüm hizmetleri ada göre sıralı döndürür; ?ara= parametresi verilirse hizmet adına göre filtreler.
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele([FromQuery] string? ara)
    {
        var sorgu = dbContext.Hizmetler.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(ara))
        {
            var aranan = ara.Trim().ToLower();
            sorgu = sorgu.Where(h => h.Ad.ToLower().Contains(aranan));
        }

        var hizmetler = await HizmetDtoProjeksiyonu(sorgu.OrderBy(h => h.Ad))
            .ToListAsync();

        return Ok(hizmetler);
    }

    // Belirtilen kimliğe sahip tek bir hizmeti döndürür; kayıt bulunamazsa 404 döner.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var sorgu = dbContext.Hizmetler
            .AsNoTracking()
            .Where(h => h.Id == id);

        var hizmet = await HizmetDtoProjeksiyonu(sorgu)
            .FirstOrDefaultAsync();

        if (hizmet is null)
        {
            return NotFound();
        }

        return Ok(hizmet);
    }

    // Entity nesnesini doğrudan döndürmemek için yalnızca gerekli alanları DTO'ya projekte eder.
    private static IQueryable<HizmetDto> HizmetDtoProjeksiyonu(IQueryable<Hizmet> sorgu) =>
        sorgu.Select(h => new HizmetDto
        {
            Id = h.Id,
            Ad = h.Ad,
            Aciklama = h.Aciklama,
            SureDakika = h.SureDakika,
            Ucret = h.Ucret
        });
}
