using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

// Veteriner CRUD işlemleri yalnızca Admin yetkisiyle kullanılabilir.
[Authorize(Roles = "Admin")]
public class VeterinerController(
    UygulamaDbContext dbContext,
    UserManager<IdentityUser> userManager,
    RoleManager<IdentityRole> roleManager,
    ITelefonServisi telefonServisi) : Controller
{
    // Veteriner, klinik ve verebildiği hizmetleri tek sorguda listeler.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var veterinerler = await dbContext.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.Hizmetler)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        return View(veterinerler);
    }

    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        await SecimListeleriniHazirla();
        return View(new VeterinerEkleViewModel());
    }

    // Identity hesabı, rol, veteriner kaydı ve N-N ilişkisini tek transaction içinde oluşturur.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerEkleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await SecimListeleriniHazirla(model.KlinikId, model.HizmetIdleri);
            return View(model);
        }

        var normalizeEposta = model.Eposta.Trim().ToLowerInvariant();
        if (await userManager.FindByEmailAsync(normalizeEposta) is not null)
        {
            ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta adresiyle zaten bir hesap bulunmaktadır.");
            await SecimListeleriniHazirla(model.KlinikId, model.HizmetIdleri);
            return View(model);
        }

        if (await telefonServisi.TelefonBaskasindaKayitliMiAsync(model.Telefon))
        {
            ModelState.AddModelError(nameof(model.Telefon), "Bu telefon numarası başka bir hesapta kayıtlı.");
            await SecimListeleriniHazirla(model.KlinikId, model.HizmetIdleri);
            return View(model);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        try
        {
            // Rol mevcut değilse oluşturulur; normalde 4. gündeki seed verisiyle hazır gelir.
            if (!await roleManager.RoleExistsAsync("Veteriner"))
            {
                var rolSonuc = await roleManager.CreateAsync(new IdentityRole("Veteriner"));
                if (!rolSonuc.Succeeded)
                {
                    ModelState.AddModelError(string.Empty, "Veteriner rolü oluşturulamadı.");
                    await transaction.RollbackAsync();
                    await SecimListeleriniHazirla(model.KlinikId, model.HizmetIdleri);
                    return View(model);
                }
            }

            var identityUser = new IdentityUser
            {
                UserName = normalizeEposta,
                Email = normalizeEposta,
                EmailConfirmed = true
            };

            var kullaniciSonuc = await userManager.CreateAsync(identityUser, model.Sifre);
            if (!kullaniciSonuc.Succeeded)
            {
                foreach (var hata in kullaniciSonuc.Errors)
                {
                    ModelState.AddModelError(string.Empty, hata.Description);
                }
                await transaction.RollbackAsync();
                await SecimListeleriniHazirla(model.KlinikId, model.HizmetIdleri);
                return View(model);
            }

            var rolAtamaSonuc = await userManager.AddToRoleAsync(identityUser, "Veteriner");
            if (!rolAtamaSonuc.Succeeded)
            {
                foreach (var hata in rolAtamaSonuc.Errors)
                {
                    ModelState.AddModelError(string.Empty, hata.Description);
                }
                await transaction.RollbackAsync();
                await SecimListeleriniHazirla(model.KlinikId, model.HizmetIdleri);
                return View(model);
            }

            var hizmetler = await dbContext.Hizmetler
                .Where(h => model.HizmetIdleri.Contains(h.Id))
                .ToListAsync();

            var veteriner = new Veteriner
            {
                AdSoyad = model.AdSoyad.Trim(),
                UzmanlikAlani = model.UzmanlikAlani.Trim(),
                Telefon = model.Telefon.Trim(),
                Eposta = normalizeEposta,
                KlinikId = model.KlinikId!.Value,
                IdentityUserId = identityUser.Id,
                Hizmetler = hizmetler
            };

            dbContext.Veterinerler.Add(veteriner);

            // Yeni veteriner için hafta içi (Pazartesi-Cuma) varsayılan 09:00-18:00 müsaitlikleri eklenir.
            foreach (var gun in CalismaKurallari.HaftaIciGunleri)
            {
                dbContext.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                {
                    Veteriner = veteriner,
                    Gun = gun,
                    BaslangicSaati = CalismaKurallari.VarsayilanBaslangicSaati,
                    BitisSaati = CalismaKurallari.VarsayilanBitisSaati
                });
            }

            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Veteriner kaydı oluşturulurken beklenmeyen bir hata oluştu.");
            await SecimListeleriniHazirla(model.KlinikId, model.HizmetIdleri);
            return View(model);
        }

        TempData["BasariMesaji"] = "Veteriner ve giriş hesabı başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await dbContext.Veterinerler
            .AsNoTracking()
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return NotFound();
        }

        var model = new VeterinerDuzenleViewModel
        {
            AdSoyad = veteriner.AdSoyad,
            UzmanlikAlani = veteriner.UzmanlikAlani,
            Telefon = veteriner.Telefon,
            Eposta = veteriner.Eposta,
            KlinikId = veteriner.KlinikId,
            Aktif = veteriner.Aktif,
            HizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList()
        };

        await SecimListeleriniHazirla(veteriner.KlinikId, model.HizmetIdleri);
        return View(model);
    }

    // Veteriner bilgilerini ve kaldırılan/eklenen N-N hizmet ilişkilerini günceller.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerDuzenleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await SecimListeleriniHazirla(model.KlinikId, model.HizmetIdleri);
            return View(model);
        }

        var veteriner = await dbContext.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return NotFound();
        }

        var yeniEposta = model.Eposta.Trim().ToLowerInvariant();
        var mevcutHesap = await userManager.FindByIdAsync(veteriner.IdentityUserId ?? string.Empty);
        var ayniEpostaBaskaHesap = await userManager.FindByEmailAsync(yeniEposta);

        if (ayniEpostaBaskaHesap is not null && ayniEpostaBaskaHesap.Id != veteriner.IdentityUserId)
        {
            ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta adresiyle zaten bir hesap bulunmaktadır.");
            await SecimListeleriniHazirla(model.KlinikId, model.HizmetIdleri);
            return View(model);
        }

        if (await telefonServisi.TelefonBaskasindaKayitliMiAsync(model.Telefon, haricVeterinerId: id))
        {
            ModelState.AddModelError(nameof(model.Telefon), "Bu telefon numarası başka bir hesapta kayıtlı.");
            await SecimListeleriniHazirla(model.KlinikId, model.HizmetIdleri);
            return View(model);
        }

        veteriner.AdSoyad = model.AdSoyad.Trim();
        veteriner.UzmanlikAlani = model.UzmanlikAlani.Trim();
        veteriner.Telefon = model.Telefon.Trim();
        veteriner.Eposta = yeniEposta;
        veteriner.KlinikId = model.KlinikId!.Value;
        veteriner.Aktif = model.Aktif;

        var seciliHizmetler = await dbContext.Hizmetler
            .Where(h => model.HizmetIdleri.Contains(h.Id))
            .ToListAsync();

        var kaldirilacakHizmetler = veteriner.Hizmetler
            .Where(h => !model.HizmetIdleri.Contains(h.Id))
            .ToList();
        foreach (var hizmet in kaldirilacakHizmetler)
        {
            veteriner.Hizmetler.Remove(hizmet);
        }

        foreach (var hizmet in seciliHizmetler.Where(h => veteriner.Hizmetler.All(mevcut => mevcut.Id != h.Id)))
        {
            veteriner.Hizmetler.Add(hizmet);
        }

        if (mevcutHesap is not null)
        {
            mevcutHesap.Email = yeniEposta;
            mevcutHesap.UserName = yeniEposta;
            var hesapSonuc = await userManager.UpdateAsync(mevcutHesap);
            if (!hesapSonuc.Succeeded)
            {
                foreach (var hata in hesapSonuc.Errors)
                {
                    ModelState.AddModelError(string.Empty, hata.Description);
                }
                await SecimListeleriniHazirla(model.KlinikId, model.HizmetIdleri);
                return View(model);
            }
        }

        await dbContext.SaveChangesAsync();
        TempData["BasariMesaji"] = "Veteriner bilgileri başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var veteriner = await dbContext.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return NotFound();
        }

        return View(veteriner);
    }

    // Randevu kontrolü sonrası veteriner kaydıyla Identity hesabını birlikte siler.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        var veteriner = await dbContext.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return NotFound();
        }

        // Randevusu olan veteriner silinemez; veri bütünlüğü korunur.
        var randevuVar = await dbContext.Randevular
            .AsNoTracking()
            .AnyAsync(r => r.VeterinerId == id);

        if (randevuVar)
        {
            TempData["HataMesaji"] = "Veterinerin randevusu bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        try
        {
            veteriner.Hizmetler.Clear();
            dbContext.VeterinerMusaitlikler.RemoveRange(veteriner.Musaitlikler);
            dbContext.Veterinerler.Remove(veteriner);
            await dbContext.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(veteriner.IdentityUserId))
            {
                var identityUser = await userManager.FindByIdAsync(veteriner.IdentityUserId);
                if (identityUser is not null)
                {
                    var silmeSonuc = await userManager.DeleteAsync(identityUser);
                    if (!silmeSonuc.Succeeded)
                    {
                        await transaction.RollbackAsync();
                        TempData["HataMesaji"] = "Veteriner giriş hesabı silinemediği için işlem iptal edildi.";
                        return RedirectToAction(nameof(Index));
                    }
                }
            }

            await transaction.CommitAsync();
            TempData["BasariMesaji"] = "Veteriner ve giriş hesabı başarıyla silindi.";
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            TempData["HataMesaji"] = "Bu kayda bağlı veriler olduğu için silinemez.";
        }
        catch
        {
            await transaction.RollbackAsync();
            TempData["HataMesaji"] = "Veteriner silinirken beklenmeyen bir hata oluştu.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task SecimListeleriniHazirla(int? klinikId = null, IEnumerable<int>? hizmetIdleri = null)
    {
        var klinikler = await dbContext.Klinikler.AsNoTracking().OrderBy(k => k.Ad).ToListAsync();
        var hizmetler = await dbContext.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();

        ViewBag.KlinikId = new SelectList(klinikler, nameof(Klinik.Id), nameof(Klinik.Ad), klinikId);
        ViewBag.Hizmetler = new MultiSelectList(hizmetler, nameof(Hizmet.Id), nameof(Hizmet.Ad), hizmetIdleri);
    }
}
