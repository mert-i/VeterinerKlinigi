using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers.Api;

// Veteriner hekim bilgilerini herkese açık olarak sunan REST API denetleyicisi.
[ApiController]
[Route("api/veterinerler")]
[AllowAnonymous]
public class VeterinerlerApiController(UygulamaDbContext dbContext) : ControllerBase
{
    // Veterinerleri ada göre sıralı döndürür; ?uzmanlik= parametresi verilirse uzmanlık alanına göre filtreler.
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele([FromQuery] string? uzmanlik)
    {
        var sorgu = dbContext.Veterinerler.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var arananUzmanlik = uzmanlik.Trim().ToLower();
            sorgu = sorgu.Where(v => v.UzmanlikAlani.ToLower().Contains(arananUzmanlik));
        }

        var veterinerler = await VeterinerDtoProjeksiyonu(sorgu.OrderBy(v => v.AdSoyad))
            .ToListAsync();

        return Ok(veterinerler);
    }

    // Belirtilen kimliğe sahip veterineri ve verdiği hizmetleri döndürür; kayıt bulunamazsa 404 döner.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var sorgu = dbContext.Veterinerler
            .AsNoTracking()
            .Where(v => v.Id == id);

        var veteriner = await VeterinerDtoProjeksiyonu(sorgu)
            .FirstOrDefaultAsync();

        if (veteriner is null)
        {
            return NotFound();
        }

        return Ok(veteriner);
    }

    // Eposta ve IdentityUserId gibi dahili alanları dışarıda bırakarak DTO projeksiyonu uygular.
    private static IQueryable<VeterinerDto> VeterinerDtoProjeksiyonu(IQueryable<Veteriner> sorgu) =>
        sorgu.Select(v => new VeterinerDto
        {
            Id = v.Id,
            AdSoyad = v.AdSoyad,
            UzmanlikAlani = v.UzmanlikAlani,
            KlinikAd = v.Klinik.Ad,
            Hizmetler = v.Hizmetler
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Aciklama = h.Aciklama,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret
                })
                .ToList()
        });
}
