using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Services;

// Randevu iş kurallarını, saat dilimi hesaplamalarını ve çakışma kontrollerini yürütür.
public class RandevuServisi(UygulamaDbContext dbContext) : IRandevuServisi
{
    public async Task<IReadOnlyList<UygunSaatDilimiViewModel>> UygunSaatDilimleriniGetirAsync(
        int veterinerId,
        DateTime tarih,
        int hizmetId)
    {
        var hizmet = await dbContext.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet is null || hizmet.SureDakika <= 0)
        {
            return [];
        }

        var veteriner = await dbContext.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);

        if (veteriner is null || veteriner.Hizmetler.All(h => h.Id != hizmetId))
        {
            return [];
        }

        return await UygunSaatDilimleriniHesaplaAsync(veteriner, tarih.Date, hizmet.SureDakika);
    }

    public async Task<RandevuIslemSonucu> RandevuOlusturAsync(string kullaniciId, RandevuAlViewModel model)
    {
        if (!model.EvcilHayvanId.HasValue ||
            !model.HizmetId.HasValue ||
            !model.VeterinerId.HasValue ||
            !model.Tarih.HasValue ||
            !model.SecilenSaat.HasValue)
        {
            return RandevuIslemSonucu.Hata("Lütfen tüm randevu bilgilerini eksiksiz doldurunuz.");
        }

        var evcilHayvanId = model.EvcilHayvanId.Value;
        var hizmetId = model.HizmetId.Value;
        var veterinerId = model.VeterinerId.Value;
        var secilenTarih = model.Tarih.Value.Date;
        var secilenSaat = model.SecilenSaat.Value;

        // Hayvanın giriş yapan hayvan sahibine ait olduğu doğrulanır.
        var hayvanSahibineAitMi = await dbContext.EvcilHayvanlar
            .AsNoTracking()
            .AnyAsync(e => e.Id == evcilHayvanId && e.HayvanSahibi.IdentityUserId == kullaniciId);

        if (!hayvanSahibineAitMi)
        {
            return RandevuIslemSonucu.Hata("Seçilen evcil hayvan bulunamadı veya hesabınıza ait değil.");
        }

        var hizmet = await dbContext.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet is null || hizmet.SureDakika <= 0)
        {
            return RandevuIslemSonucu.Hata("Seçilen hizmet bulunamadı.");
        }

        var veteriner = await dbContext.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);

        if (veteriner is null)
        {
            return RandevuIslemSonucu.Hata("Seçilen veteriner bulunamadı.");
        }

        if (veteriner.Hizmetler.All(h => h.Id != hizmetId))
        {
            return RandevuIslemSonucu.Hata("Seçilen veteriner bu hizmeti vermemektedir.");
        }

        var randevuTarihi = secilenTarih.Add(secilenSaat);
        if (randevuTarihi <= DateTime.Now)
        {
            return RandevuIslemSonucu.Hata("Randevu tarihi ve saati gelecek bir zaman olmalıdır.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        try
        {
            // Kayıt anında uygun saat dilimi ve çakışma kontrolü tekrar çalıştırılır.
            var uygunDilimler = await UygunSaatDilimleriniHesaplaAsync(veteriner, secilenTarih, hizmet.SureDakika);
            var dilimUygunMu = uygunDilimler.Any(d => d.Baslangic == secilenSaat);

            if (!dilimUygunMu)
            {
                await transaction.RollbackAsync();
                return RandevuIslemSonucu.Hata("Seçilen saat dilimi artık uygun değil. Lütfen başka bir saat seçiniz.");
            }

            var yeniRandevu = new Randevu
            {
                RandevuTarihi = randevuTarihi,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                KlinikId = veteriner.KlinikId
            };

            dbContext.Randevular.Add(yeniRandevu);
            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            return RandevuIslemSonucu.Basari(yeniRandevu.Id);
        }
        catch
        {
            await transaction.RollbackAsync();
            return RandevuIslemSonucu.Hata("Randevu oluşturulurken beklenmeyen bir hata oluştu.");
        }
    }

    public async Task<List<RandevuListeOgesiViewModel>> SahipRandevulariniGetirAsync(string kullaniciId)
    {
        return await dbContext.Randevular
            .AsNoTracking()
            .Where(r => r.EvcilHayvan.HayvanSahibi.IdentityUserId == kullaniciId)
            .OrderByDescending(r => r.RandevuTarihi)
            .Select(r => new RandevuListeOgesiViewModel
            {
                Id = r.Id,
                RandevuTarihi = r.RandevuTarihi,
                SureDakika = r.SureDakika,
                Ucret = r.Ucret,
                Durum = r.Durum,
                EvcilHayvanId = r.EvcilHayvanId,
                EvcilHayvanAd = r.EvcilHayvan.Ad,
                EvcilHayvanTur = r.EvcilHayvan.Tur,
                HayvanSahibiAdSoyad = r.EvcilHayvan.HayvanSahibi.AdSoyad,
                HayvanSahibiTelefon = r.EvcilHayvan.HayvanSahibi.Telefon,
                VeterinerId = r.VeterinerId,
                VeterinerAdSoyad = r.Veteriner.AdSoyad,
                HizmetId = r.HizmetId,
                HizmetAd = r.Hizmet.Ad,
                KlinikAd = r.Klinik.Ad
            })
            .ToListAsync();
    }

    public async Task<RandevuOnayViewModel?> SahipRandevuOnayGetirAsync(int randevuId, string kullaniciId)
    {
        return await dbContext.Randevular
            .AsNoTracking()
            .Where(r => r.Id == randevuId && r.EvcilHayvan.HayvanSahibi.IdentityUserId == kullaniciId)
            .Select(r => new RandevuOnayViewModel
            {
                Id = r.Id,
                RandevuTarihi = r.RandevuTarihi,
                SureDakika = r.SureDakika,
                Ucret = r.Ucret,
                Durum = r.Durum,
                EvcilHayvanAd = r.EvcilHayvan.Ad,
                HayvanSahibiAdSoyad = r.EvcilHayvan.HayvanSahibi.AdSoyad,
                VeterinerAdSoyad = r.Veteriner.AdSoyad,
                HizmetAd = r.Hizmet.Ad,
                KlinikAd = r.Klinik.Ad
            })
            .FirstOrDefaultAsync();
    }

    public async Task<RandevuIslemSonucu> SahipRandevuIptalEtAsync(int randevuId, string kullaniciId)
    {
        var randevu = await dbContext.Randevular
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan.HayvanSahibi.IdentityUserId == kullaniciId);

        if (randevu is null)
        {
            return RandevuIslemSonucu.Bulunamadi();
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return RandevuIslemSonucu.Hata("Yalnızca 'Bekliyor' durumundaki randevular iptal edilebilir.");
        }

        dbContext.Randevular.Remove(randevu);
        await dbContext.SaveChangesAsync();

        return RandevuIslemSonucu.Basari(randevuId);
    }

    public async Task<(bool VeterinerBulundu, List<RandevuListeOgesiViewModel> Randevular)> VeterinerRandevulariniGetirAsync(
        string kullaniciId)
    {
        var veterinerId = await dbContext.Veterinerler
            .AsNoTracking()
            .Where(v => v.IdentityUserId == kullaniciId)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync();

        if (!veterinerId.HasValue)
        {
            return (false, []);
        }

        var randevular = await dbContext.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerId == veterinerId.Value)
            .OrderByDescending(r => r.RandevuTarihi)
            .Select(r => new RandevuListeOgesiViewModel
            {
                Id = r.Id,
                RandevuTarihi = r.RandevuTarihi,
                SureDakika = r.SureDakika,
                Ucret = r.Ucret,
                Durum = r.Durum,
                EvcilHayvanId = r.EvcilHayvanId,
                EvcilHayvanAd = r.EvcilHayvan.Ad,
                EvcilHayvanTur = r.EvcilHayvan.Tur,
                HayvanSahibiAdSoyad = r.EvcilHayvan.HayvanSahibi.AdSoyad,
                HayvanSahibiTelefon = r.EvcilHayvan.HayvanSahibi.Telefon,
                VeterinerId = r.VeterinerId,
                VeterinerAdSoyad = r.Veteriner.AdSoyad,
                HizmetId = r.HizmetId,
                HizmetAd = r.Hizmet.Ad,
                KlinikAd = r.Klinik.Ad
            })
            .ToListAsync();

        return (true, randevular);
    }

    public async Task<RandevuIslemSonucu> VeterinerRandevuDurumGuncelleAsync(
        int randevuId,
        string kullaniciId,
        RandevuDurumu yeniDurum)
    {
        if (yeniDurum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Reddedildi))
        {
            return RandevuIslemSonucu.Hata("Yalnızca onaylama veya reddetme işlemi yapılabilir.");
        }

        var randevu = await dbContext.Randevular
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.Veteriner.IdentityUserId == kullaniciId);

        if (randevu is null)
        {
            return RandevuIslemSonucu.Bulunamadi();
        }

        // Yalnızca Bekliyor durumundan Onaylandi veya Reddedildi durumuna geçişe izin verilir.
        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return RandevuIslemSonucu.Hata("Yalnızca 'Bekliyor' durumundaki randevular güncellenebilir.");
        }

        randevu.Durum = yeniDurum;
        await dbContext.SaveChangesAsync();

        return RandevuIslemSonucu.Basari(randevu.Id);
    }

    public async Task<List<RandevuListeOgesiViewModel>> AdminRandevulariniGetirAsync(
        RandevuDurumu? durum,
        int? veterinerId,
        DateTime? baslangicTarihi,
        DateTime? bitisTarihi)
    {
        var sorgu = dbContext.Randevular
            .AsNoTracking()
            .AsQueryable();

        if (durum.HasValue)
        {
            sorgu = sorgu.Where(r => r.Durum == durum.Value);
        }

        if (veterinerId.HasValue)
        {
            sorgu = sorgu.Where(r => r.VeterinerId == veterinerId.Value);
        }

        if (baslangicTarihi.HasValue)
        {
            var baslangic = baslangicTarihi.Value.Date;
            sorgu = sorgu.Where(r => r.RandevuTarihi >= baslangic);
        }

        if (bitisTarihi.HasValue)
        {
            var bitisSonrasi = bitisTarihi.Value.Date.AddDays(1);
            sorgu = sorgu.Where(r => r.RandevuTarihi < bitisSonrasi);
        }

        return await sorgu
            .OrderByDescending(r => r.RandevuTarihi)
            .Select(r => new RandevuListeOgesiViewModel
            {
                Id = r.Id,
                RandevuTarihi = r.RandevuTarihi,
                SureDakika = r.SureDakika,
                Ucret = r.Ucret,
                Durum = r.Durum,
                EvcilHayvanId = r.EvcilHayvanId,
                EvcilHayvanAd = r.EvcilHayvan.Ad,
                EvcilHayvanTur = r.EvcilHayvan.Tur,
                HayvanSahibiAdSoyad = r.EvcilHayvan.HayvanSahibi.AdSoyad,
                HayvanSahibiTelefon = r.EvcilHayvan.HayvanSahibi.Telefon,
                VeterinerId = r.VeterinerId,
                VeterinerAdSoyad = r.Veteriner.AdSoyad,
                HizmetId = r.HizmetId,
                HizmetAd = r.Hizmet.Ad,
                KlinikAd = r.Klinik.Ad
            })
            .ToListAsync();
    }

    public async Task<RandevuOnayViewModel?> AdminRandevuOnayGetirAsync(int randevuId)
    {
        return await dbContext.Randevular
            .AsNoTracking()
            .Where(r => r.Id == randevuId)
            .Select(r => new RandevuOnayViewModel
            {
                Id = r.Id,
                RandevuTarihi = r.RandevuTarihi,
                SureDakika = r.SureDakika,
                Ucret = r.Ucret,
                Durum = r.Durum,
                EvcilHayvanAd = r.EvcilHayvan.Ad,
                HayvanSahibiAdSoyad = r.EvcilHayvan.HayvanSahibi.AdSoyad,
                VeterinerAdSoyad = r.Veteriner.AdSoyad,
                HizmetAd = r.Hizmet.Ad,
                KlinikAd = r.Klinik.Ad
            })
            .FirstOrDefaultAsync();
    }

    public async Task<RandevuIslemSonucu> AdminRandevuSilAsync(int randevuId)
    {
        var randevu = await dbContext.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null)
        {
            return RandevuIslemSonucu.Bulunamadi();
        }

        dbContext.Randevular.Remove(randevu);
        try
        {
            await dbContext.SaveChangesAsync();
            return RandevuIslemSonucu.Basari(randevuId);
        }
        catch (DbUpdateException)
        {
            return RandevuIslemSonucu.Hata("Bu randevuya bağlı kayıtlar nedeniyle silme işlemi tamamlanamadı.");
        }
    }

    public async Task<MuayeneNotuFormViewModel?> VeterinerMuayeneNotuFormGetirAsync(int randevuId, string kullaniciId)
    {
        return await dbContext.Randevular
            .AsNoTracking()
            .Where(r => r.Id == randevuId && r.Veteriner.IdentityUserId == kullaniciId)
            .Select(r => new MuayeneNotuFormViewModel
            {
                RandevuId = r.Id,
                RandevuTarihi = r.RandevuTarihi,
                EvcilHayvanAd = r.EvcilHayvan.Ad,
                EvcilHayvanTur = r.EvcilHayvan.Tur,
                HayvanSahibiAdSoyad = r.EvcilHayvan.HayvanSahibi.AdSoyad,
                HizmetAd = r.Hizmet.Ad,
                Durum = r.Durum,
                NotMevcutMu = r.MuayeneNotu != null,
                Tani = r.MuayeneNotu != null ? r.MuayeneNotu.Tani : string.Empty,
                TedaviVeAciklama = r.MuayeneNotu != null ? r.MuayeneNotu.TedaviVeAciklama : string.Empty,
                OlusturulmaTarihi = r.MuayeneNotu != null ? r.MuayeneNotu.OlusturulmaTarihi : null
            })
            .FirstOrDefaultAsync();
    }

    // Veterinerin kendi Onaylandi veya Tamamlandi randevusu için tekil muayene notunu kaydeder/günceller.
    public async Task<RandevuIslemSonucu> VeterinerMuayeneNotuKaydetAsync(
        int randevuId,
        string kullaniciId,
        MuayeneNotuFormViewModel model)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var randevu = await dbContext.Randevular
                .Include(r => r.MuayeneNotu)
                .FirstOrDefaultAsync(r => r.Id == randevuId && r.Veteriner.IdentityUserId == kullaniciId);

            if (randevu is null)
            {
                await transaction.RollbackAsync();
                return RandevuIslemSonucu.Bulunamadi();
            }

            if (randevu.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
            {
                await transaction.RollbackAsync();
                return RandevuIslemSonucu.Hata(
                    "Yalnızca 'Onaylandı' veya 'Tamamlandı' durumundaki randevular için muayene notu kaydedilebilir.");
            }

            var tani = model.Tani.Trim();
            var tedaviVeAciklama = model.TedaviVeAciklama.Trim();

            if (tani.Length < 3 || tani.Length > 200)
            {
                await transaction.RollbackAsync();
                return RandevuIslemSonucu.Hata("Tanı en az 3, en fazla 200 karakter olmalıdır.");
            }

            if (string.IsNullOrWhiteSpace(tedaviVeAciklama) || tedaviVeAciklama.Length > 2000)
            {
                await transaction.RollbackAsync();
                return RandevuIslemSonucu.Hata("Tedavi ve açıklama zorunludur ve en fazla 2000 karakter olabilir.");
            }

            if (randevu.MuayeneNotu is null)
            {
                // Randevu başına en fazla bir muayene notu oluşturulur ve tarih sunucuda atanır.
                var yeniNot = new MuayeneNotu
                {
                    RandevuId = randevu.Id,
                    Tani = tani,
                    TedaviVeAciklama = tedaviVeAciklama,
                    OlusturulmaTarihi = DateTime.Now
                };

                dbContext.MuayeneNotlari.Add(yeniNot);
            }
            else
            {
                // 1-1 ilişki gereği mevcut not güncellenir; ikinci bir not kaydı açılmaz.
                randevu.MuayeneNotu.Tani = tani;
                randevu.MuayeneNotu.TedaviVeAciklama = tedaviVeAciklama;
            }

            // Not kaydedildiğinde randevu durumu aynı transaction içinde Tamamlandi olarak güncellenir.
            randevu.Durum = RandevuDurumu.Tamamlandi;

            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            return RandevuIslemSonucu.Basari(randevu.Id);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            return RandevuIslemSonucu.Hata("Muayene notu kaydedilirken veritabanı kısıtı nedeniyle işlem tamamlanamadı.");
        }
        catch
        {
            await transaction.RollbackAsync();
            return RandevuIslemSonucu.Hata("Muayene notu kaydedilirken beklenmeyen bir hata oluştu.");
        }
    }

    public async Task<MuayeneNotuDetayViewModel?> SahipMuayeneNotuGetirAsync(int randevuId, string kullaniciId)
    {
        return await dbContext.Randevular
            .AsNoTracking()
            .Where(r => r.Id == randevuId && r.EvcilHayvan.HayvanSahibi.IdentityUserId == kullaniciId)
            .Select(r => new MuayeneNotuDetayViewModel
            {
                RandevuId = r.Id,
                RandevuTarihi = r.RandevuTarihi,
                Durum = r.Durum,
                EvcilHayvanId = r.EvcilHayvanId,
                EvcilHayvanAd = r.EvcilHayvan.Ad,
                EvcilHayvanTur = r.EvcilHayvan.Tur,
                VeterinerAdSoyad = r.Veteriner.AdSoyad,
                HizmetAd = r.Hizmet.Ad,
                KlinikAd = r.Klinik.Ad,
                NotMevcutMu = r.MuayeneNotu != null,
                Tani = r.MuayeneNotu != null ? r.MuayeneNotu.Tani : null,
                TedaviVeAciklama = r.MuayeneNotu != null ? r.MuayeneNotu.TedaviVeAciklama : null,
                OlusturulmaTarihi = r.MuayeneNotu != null ? r.MuayeneNotu.OlusturulmaTarihi : null
            })
            .FirstOrDefaultAsync();
    }

    public async Task<YonetimOzetViewModel> AdminYonetimOzetiniGetirAsync()
    {
        return new YonetimOzetViewModel
        {
            ToplamRandevuSayisi = await dbContext.Randevular.CountAsync(),
            BekleyenRandevuSayisi = await dbContext.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            HayvanSayisi = await dbContext.EvcilHayvanlar.CountAsync(),
            VeterinerSayisi = await dbContext.Veterinerler.CountAsync()
        };
    }

    // Veteriner müsaitliğini klinik saatleriyle kesiştirir, hizmet süresine böler ve aktif çakışmaları eler.
    private async Task<IReadOnlyList<UygunSaatDilimiViewModel>> UygunSaatDilimleriniHesaplaAsync(
        Veteriner veteriner,
        DateTime tarih,
        int sureDakika)
    {
        var gunBaslangic = tarih.Date;
        if (gunBaslangic < DateTime.Today)
        {
            return [];
        }

        var gunBitis = gunBaslangic.AddDays(1);
        var musaitlikler = await dbContext.VeterinerMusaitlikler
            .AsNoTracking()
            .Where(m => m.VeterinerId == veteriner.Id && m.Gun == gunBaslangic.DayOfWeek)
            .OrderBy(m => m.BaslangicSaati)
            .ToListAsync();

        if (musaitlikler.Count == 0)
        {
            return [];
        }

        // Yalnızca Bekliyor ve Onaylandi durumundaki randevular saat dilimini bloklar; Reddedildi bloklamaz.
        var aktifRandevular = await dbContext.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerId == veteriner.Id
                && r.RandevuTarihi >= gunBaslangic
                && r.RandevuTarihi < gunBitis
                && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
            .Select(r => new { r.RandevuTarihi, r.SureDakika })
            .ToListAsync();

        var klinikAcilis = veteriner.Klinik.AcilisSaati;
        var klinikKapanis = veteriner.Klinik.KapanisSaati;
        var hizmetSuresi = TimeSpan.FromMinutes(sureDakika);
        var simdi = DateTime.Now;

        var dilimler = new List<UygunSaatDilimiViewModel>();
        var eklenenBaslangiclar = new HashSet<TimeSpan>();

        foreach (var musaitlik in musaitlikler)
        {
            var etkinBaslangic = musaitlik.BaslangicSaati > klinikAcilis
                ? musaitlik.BaslangicSaati
                : klinikAcilis;

            var etkinBitis = musaitlik.BitisSaati < klinikKapanis
                ? musaitlik.BitisSaati
                : klinikKapanis;

            if (etkinBitis <= etkinBaslangic)
            {
                continue;
            }

            for (var baslangic = etkinBaslangic; baslangic + hizmetSuresi <= etkinBitis; baslangic += hizmetSuresi)
            {
                var bitis = baslangic + hizmetSuresi;
                var slotBaslangicTarih = gunBaslangic.Add(baslangic);
                var slotBitisTarih = gunBaslangic.Add(bitis);

                if (slotBaslangicTarih <= simdi)
                {
                    continue;
                }

                // Yarı açık aralık [slotBaslangic, slotBitis) ile mevcut randevu aralığının çakışması kontrol edilir.
                var cakismaVar = aktifRandevular.Any(r =>
                    slotBaslangicTarih < r.RandevuTarihi.AddMinutes(r.SureDakika) &&
                    slotBitisTarih > r.RandevuTarihi);

                if (!cakismaVar && eklenenBaslangiclar.Add(baslangic))
                {
                    dilimler.Add(new UygunSaatDilimiViewModel
                    {
                        Baslangic = baslangic,
                        Bitis = bitis
                    });
                }
            }
        }

        return dilimler.OrderBy(d => d.Baslangic).ToList();
    }
}
