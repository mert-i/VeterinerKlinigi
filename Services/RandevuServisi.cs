using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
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

        var bitisSaati = secilenSaat + TimeSpan.FromMinutes(hizmet.SureDakika);
        if (CalismaKurallari.OgleArasiIleCakisiyorMu(secilenSaat, bitisSaati))
        {
            return RandevuIslemSonucu.Hata("12:00-13:00 öğle arasında randevu alınamaz.");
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

        var (gecerli, hataMesaji) = DurumGecisiniDogrula(
            randevu.Durum,
            RandevuDurumu.IptalEdildi,
            RandevuIslemYapan.HayvanSahibi);

        if (!gecerli)
        {
            return RandevuIslemSonucu.Hata(hataMesaji!);
        }

        // İptal edilen randevu kaydı silinmez; durumu IptalEdildi olarak işaretlenir.
        randevu.Durum = RandevuDurumu.IptalEdildi;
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
        if (!Enum.IsDefined(yeniDurum))
        {
            return RandevuIslemSonucu.Hata("Geçerli bir randevu durumu belirtilmelidir.");
        }

        var randevu = await dbContext.Randevular
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.Veteriner.IdentityUserId == kullaniciId);

        if (randevu is null)
        {
            return RandevuIslemSonucu.Bulunamadi();
        }

        var (gecerli, hataMesaji) = DurumGecisiniDogrula(
            randevu.Durum,
            yeniDurum,
            RandevuIslemYapan.Veteriner);

        if (!gecerli)
        {
            return RandevuIslemSonucu.Hata(hataMesaji!);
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

    public async Task<RandevuIslemSonucu> AdminRandevuIptalEtAsync(int randevuId)
    {
        var randevu = await dbContext.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null)
        {
            return RandevuIslemSonucu.Bulunamadi();
        }

        var (gecerli, hataMesaji) = DurumGecisiniDogrula(
            randevu.Durum,
            RandevuDurumu.IptalEdildi,
            RandevuIslemYapan.Admin);

        if (!gecerli)
        {
            return RandevuIslemSonucu.Hata(hataMesaji!);
        }

        // İptal edilen randevu kaydı silinmez; durumu IptalEdildi olarak güncellenir.
        randevu.Durum = RandevuDurumu.IptalEdildi;
        await dbContext.SaveChangesAsync();

        return RandevuIslemSonucu.Basari(randevu.Id);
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

            if (randevu.Durum != RandevuDurumu.Tamamlandi)
            {
                var (gecerli, hataMesaji) = DurumGecisiniDogrula(
                    randevu.Durum,
                    RandevuDurumu.Tamamlandi,
                    RandevuIslemYapan.Veteriner,
                    muayeneNotuKaydiMi: true);

                if (!gecerli)
                {
                    await transaction.RollbackAsync();
                    return RandevuIslemSonucu.Hata(hataMesaji!);
                }
            }

            if (randevu.RandevuTarihi > DateTime.Now)
            {
                await transaction.RollbackAsync();
                return RandevuIslemSonucu.Hata("Randevu saati gelmeden muayene notu girilemez.");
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

            // Not kaydedildiğinde Onaylandi durumundaki randevu aynı transaction içinde Tamamlandi olarak güncellenir.
            if (randevu.Durum == RandevuDurumu.Onaylandi)
            {
                randevu.Durum = RandevuDurumu.Tamamlandi;
            }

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

    public async Task<AdminRandevuDuzenleViewModel?> AdminRandevuDuzenleFormGetirAsync(int randevuId)
    {
        return await dbContext.Randevular
            .AsNoTracking()
            .Where(r => r.Id == randevuId)
            .Select(r => new AdminRandevuDuzenleViewModel
            {
                Id = r.Id,
                EvcilHayvanAd = r.EvcilHayvan.Ad,
                HayvanSahibiAdSoyad = r.EvcilHayvan.HayvanSahibi.AdSoyad,
                VeterinerAdSoyad = r.Veteriner.AdSoyad,
                HizmetAd = r.Hizmet.Ad,
                KlinikAd = r.Klinik.Ad,
                SureDakika = r.SureDakika,
                Ucret = r.Ucret,
                RandevuTarihi = r.RandevuTarihi,
                MevcutDurum = r.Durum
            })
            .FirstOrDefaultAsync();
    }

    // Admin için randevunun yalnızca tarih-saatini iş kurallarına göre günceller; durum değiştirilemez.
    public async Task<RandevuIslemSonucu> RandevuGuncelleAsync(int randevuId, DateTime yeniTarihSaat)
    {
        var normalizeTarihSaat = new DateTime(
            yeniTarihSaat.Year,
            yeniTarihSaat.Month,
            yeniTarihSaat.Day,
            yeniTarihSaat.Hour,
            yeniTarihSaat.Minute,
            0);

        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var randevu = await dbContext.Randevular
                .Include(r => r.Klinik)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu is null)
            {
                await transaction.RollbackAsync();
                return RandevuIslemSonucu.Bulunamadi();
            }

            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                await transaction.RollbackAsync();
                return RandevuIslemSonucu.Hata(
                    "Yalnızca 'Bekliyor' durumundaki randevuların tarih-saati düzenlenebilir.");
            }

            if (normalizeTarihSaat <= DateTime.Now)
            {
                await transaction.RollbackAsync();
                return RandevuIslemSonucu.Hata("Randevu tarihi ve saati gelecek bir zaman olmalıdır.");
            }

            var gunBaslangic = normalizeTarihSaat.Date;
            var gunBitis = gunBaslangic.AddDays(1);
            var yeniBaslangicSaati = normalizeTarihSaat.TimeOfDay;
            var yeniBitisSaati = yeniBaslangicSaati + TimeSpan.FromMinutes(randevu.SureDakika);

            if (CalismaKurallari.OgleArasiIleCakisiyorMu(yeniBaslangicSaati, yeniBitisSaati))
            {
                await transaction.RollbackAsync();
                return RandevuIslemSonucu.Hata("12:00-13:00 öğle arasında randevu alınamaz.");
            }

            // Veterinerin o günkü müsaitlik aralıkları klinik çalışma saatleriyle kesiştirilir.
            var musaitlikler = await dbContext.VeterinerMusaitlikler
                .AsNoTracking()
                .Where(m => m.VeterinerId == randevu.VeterinerId && m.Gun == gunBaslangic.DayOfWeek)
                .ToListAsync();

            var klinikAcilis = randevu.Klinik.AcilisSaati;
            var klinikKapanis = randevu.Klinik.KapanisSaati;

            var musaitlikUygunMu = musaitlikler.Any(m =>
            {
                var etkinBaslangic = m.BaslangicSaati > klinikAcilis ? m.BaslangicSaati : klinikAcilis;
                var etkinBitis = m.BitisSaati < klinikKapanis ? m.BitisSaati : klinikKapanis;
                return etkinBitis > etkinBaslangic
                    && yeniBaslangicSaati >= etkinBaslangic
                    && yeniBitisSaati <= etkinBitis;
            });

            if (!musaitlikUygunMu)
            {
                await transaction.RollbackAsync();
                return RandevuIslemSonucu.Hata(
                    "Seçilen tarih ve saat veterinerin müsaitlik veya klinik çalışma saatleri dışındadır.");
            }

            var yeniBitisTarihSaat = normalizeTarihSaat.AddMinutes(randevu.SureDakika);

            // Randevunun kendisi hariç tutulur; yalnızca aktif (Bekliyor/Onaylandi) randevularla çakışma kontrol edilir.
            var ayniGunAktifRandevular = await dbContext.Randevular
                .AsNoTracking()
                .Where(r => r.Id != randevu.Id
                    && r.VeterinerId == randevu.VeterinerId
                    && r.RandevuTarihi >= gunBaslangic
                    && r.RandevuTarihi < gunBitis
                    && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
                .Select(r => new { r.RandevuTarihi, r.SureDakika })
                .ToListAsync();

            var cakismaVar = ayniGunAktifRandevular.Any(r =>
                normalizeTarihSaat < r.RandevuTarihi.AddMinutes(r.SureDakika) &&
                yeniBitisTarihSaat > r.RandevuTarihi);

            if (cakismaVar)
            {
                await transaction.RollbackAsync();
                return RandevuIslemSonucu.Hata(
                    "Seçilen saat dilimi veterinerin başka bir aktif randevusu ile çakışmaktadır.");
            }

            randevu.RandevuTarihi = normalizeTarihSaat;

            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            return RandevuIslemSonucu.Basari(randevu.Id);
        }
        catch
        {
            await transaction.RollbackAsync();
            return RandevuIslemSonucu.Hata("Randevu güncellenirken beklenmeyen bir hata oluştu.");
        }
    }

    // Seçilen hizmet ve tarih için o hizmeti verebilen veterinerleri ve uygun saat dilimlerini getirir.
    public async Task<HizmetUygunlukDto> HizmetIcinUygunSaatleriGetirAsync(int hizmetId, DateTime tarih)
    {
        var tarihMetni = tarih.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        if (hizmetId <= 0)
        {
            return new HizmetUygunlukDto
            {
                Basarili = false,
                HizmetBulundu = false,
                Mesaj = "Geçerli bir hizmet numarası belirtilmelidir.",
                HizmetId = hizmetId,
                Tarih = tarihMetni
            };
        }

        var hizmet = await dbContext.Hizmetler
            .AsNoTracking()
            .Where(h => h.Id == hizmetId)
            .Select(h => new { h.Id, h.Ad, h.SureDakika, h.Ucret })
            .FirstOrDefaultAsync();

        if (hizmet is null)
        {
            return new HizmetUygunlukDto
            {
                Basarili = false,
                HizmetBulundu = false,
                Mesaj = "Belirtilen hizmet bulunamadı.",
                HizmetId = hizmetId,
                Tarih = tarihMetni
            };
        }

        if (tarih.Date < DateTime.Today)
        {
            return new HizmetUygunlukDto
            {
                Basarili = false,
                HizmetBulundu = true,
                Mesaj = "Geçmiş bir tarih için uygun saat sorgulanamaz.",
                HizmetId = hizmet.Id,
                HizmetAd = hizmet.Ad,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Tarih = tarihMetni
            };
        }

        var veterinerler = await dbContext.Veterinerler
            .AsNoTracking()
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmet.Id))
            .OrderBy(v => v.AdSoyad)
            .Select(v => new
            {
                v.Id,
                v.AdSoyad,
                v.UzmanlikAlani,
                KlinikAd = v.Klinik.Ad
            })
            .ToListAsync();

        var sonuc = new HizmetUygunlukDto
        {
            Basarili = true,
            HizmetBulundu = true,
            HizmetId = hizmet.Id,
            HizmetAd = hizmet.Ad,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Tarih = tarihMetni
        };

        if (veterinerler.Count == 0)
        {
            sonuc.Mesaj = "Bu hizmeti verebilen veteriner bulunamadı.";
            return sonuc;
        }

        foreach (var veteriner in veterinerler)
        {
            var dilimler = await UygunSaatDilimleriniGetirAsync(veteriner.Id, tarih.Date, hizmet.Id);
            sonuc.Veterinerler.Add(new VeterinerUygunlukDto
            {
                VeterinerId = veteriner.Id,
                AdSoyad = veteriner.AdSoyad,
                UzmanlikAlani = veteriner.UzmanlikAlani,
                KlinikAd = veteriner.KlinikAd,
                UygunSaatler = dilimler
                    .Select(d => new SaatDilimiDto
                    {
                        Baslangic = d.Baslangic.ToString(@"hh\:mm"),
                        Bitis = d.Bitis.ToString(@"hh\:mm")
                    })
                    .ToList()
            });
        }

        if (sonuc.Veterinerler.All(v => v.UygunSaatler.Count == 0))
        {
            sonuc.Mesaj = "Seçilen tarihte uygun saat dilimi bulunamadı.";
        }

        return sonuc;
    }

    // Giriş yapan kullanıcının adı verilen evcil hayvanının geçmiş ve yaklaşan aşılarını döndürür.
    public async Task<AsiTakvimiDto> SahipEvcilHayvanAsiTakvimiGetirAsync(string kullaniciId, string hayvanAdi)
    {
        var (bulundu, hataMesaji, hayvan) = await SahipEvcilHayvaniniAdlaBulAsync(kullaniciId, hayvanAdi);
        if (!bulundu || hayvan is null)
        {
            return new AsiTakvimiDto
            {
                HayvanBulundu = false,
                Mesaj = hataMesaji
            };
        }

        var bugun = DateTime.Today;
        var asilar = await dbContext.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.EvcilHayvanId == hayvan.Id)
            .OrderByDescending(a => a.YapildigiTarih)
            .ThenByDescending(a => a.Id)
            .Select(a => new
            {
                a.AsiAdi,
                a.YapildigiTarih,
                a.SonrakiDozTarihi,
                a.Notlar
            })
            .ToListAsync();

        var gecmisAsilar = asilar
            .Where(a => a.YapildigiTarih.Date <= bugun)
            .Select(a => new AsiKaydiOzetDto
            {
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                SonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Notlar = a.Notlar
            })
            .ToList();

        var yaklasanAsilar = asilar
            .Where(a => (a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date >= bugun)
                || a.YapildigiTarih.Date > bugun)
            .OrderBy(a => a.SonrakiDozTarihi ?? a.YapildigiTarih)
            .Select(a => new AsiKaydiOzetDto
            {
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                SonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Notlar = a.Notlar
            })
            .ToList();

        return new AsiTakvimiDto
        {
            HayvanBulundu = true,
            EvcilHayvanAd = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            GecmisAsilar = gecmisAsilar,
            YaklasanAsilar = yaklasanAsilar,
            Mesaj = asilar.Count == 0 ? "Bu evcil hayvana ait aşı kaydı bulunmamaktadır." : null
        };
    }

    // Giriş yapan kullanıcının hayvan adıyla mevcut RandevuOlusturAsync iş kuralları üzerinden randevu oluşturur.
    public async Task<RandevuIslemSonucu> HayvanAdiylaRandevuOlusturAsync(
        string kullaniciId,
        string hayvanAdi,
        int hizmetId,
        int veterinerId,
        DateTime tarih,
        TimeSpan saat)
    {
        var (bulundu, hataMesaji, hayvan) = await SahipEvcilHayvaniniAdlaBulAsync(kullaniciId, hayvanAdi);
        if (!bulundu || hayvan is null)
        {
            return RandevuIslemSonucu.Hata(hataMesaji ?? "Evcil hayvan bulunamadı.");
        }

        var model = new RandevuAlViewModel
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Tarih = tarih.Date,
            SecilenSaat = saat
        };

        return await RandevuOlusturAsync(kullaniciId, model);
    }

    // Yalnızca giriş yapan hayvan sahibine ait evcil hayvanlar arasında Türkçe büyük/küçük harf duyarsız arama yapar.
    private async Task<(bool Bulundu, string? HataMesaji, EvcilHayvanOzet? Hayvan)> SahipEvcilHayvaniniAdlaBulAsync(
        string kullaniciId,
        string hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return (false, "Kullanıcı kimliği doğrulanamadı.", null);
        }

        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return (false, "Evcil hayvan adı boş olamaz.", null);
        }

        var arananAd = hayvanAdi.Trim();
        var sahipHayvanlari = await dbContext.EvcilHayvanlar
            .AsNoTracking()
            .Where(e => e.HayvanSahibi.IdentityUserId == kullaniciId)
            .Select(e => new EvcilHayvanOzet(e.Id, e.Ad, e.Tur, e.Irk))
            .ToListAsync();

        var turkceKiyas = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
        var eslesenler = sahipHayvanlari
            .Where(h => turkceKiyas.Compare(h.Ad.Trim(), arananAd, CompareOptions.IgnoreCase) == 0)
            .ToList();

        if (eslesenler.Count == 0)
        {
            return (false, $"'{arananAd}' adlı evcil hayvan bulunamadı.", null);
        }

        if (eslesenler.Count > 1)
        {
            return (false, $"Hesabınızda '{arananAd}' adlı birden fazla evcil hayvan kayıtlı olduğu için tekil seçim yapılamadı.", null);
        }

        return (true, null, eslesenler[0]);
    }

    private sealed record EvcilHayvanOzet(int Id, string Ad, string Tur, string Irk);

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
        // SQLite ORDER BY içinde TimeSpan desteklemediğinden sıralama bellek tarafında yapılır.
        var musaitlikler = (await dbContext.VeterinerMusaitlikler
            .AsNoTracking()
            .Where(m => m.VeterinerId == veteriner.Id && m.Gun == gunBaslangic.DayOfWeek)
            .ToListAsync())
            .OrderBy(m => m.BaslangicSaati)
            .ToList();

        if (musaitlikler.Count == 0)
        {
            return [];
        }

        // Yalnızca Bekliyor ve Onaylandi durumundaki randevular saat dilimini bloklar; Reddedildi, Tamamlandi ve IptalEdildi bloklamaz.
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
                if (CalismaKurallari.OgleArasiIleCakisiyorMu(baslangic, bitis))
                {
                    continue;
                }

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

    private enum RandevuIslemYapan
    {
        Veteriner,
        HayvanSahibi,
        Admin
    }

    // Tüm randevu durum geçiş kurallarını tek merkezde doğrular.
    private static (bool Gecerli, string? HataMesaji) DurumGecisiniDogrula(
        RandevuDurumu mevcutDurum,
        RandevuDurumu hedefDurum,
        RandevuIslemYapan islemYapan,
        bool muayeneNotuKaydiMi = false)
    {
        if (mevcutDurum is RandevuDurumu.Reddedildi or RandevuDurumu.Tamamlandi or RandevuDurumu.IptalEdildi)
        {
            return (false, "Reddedildi, Tamamlandı veya İptal edildi durumundaki randevular değiştirilemez.");
        }

        if (hedefDurum == RandevuDurumu.Bekliyor)
        {
            return (false, "Hiçbir randevu sonradan 'Bekliyor' durumuna getirilemez.");
        }

        if (islemYapan == RandevuIslemYapan.Admin)
        {
            if (hedefDurum == RandevuDurumu.IptalEdildi)
            {
                return mevcutDurum is RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi
                    ? (true, null)
                    : (false, "Yalnızca 'Bekliyor' veya 'Onaylandı' durumundaki randevular iptal edilebilir.");
            }

            return (false, "Admin randevuyu onaylayamaz veya reddedemez; yalnızca 'Bekliyor' veya 'Onaylandı' randevuları iptal edebilir.");
        }

        if (islemYapan == RandevuIslemYapan.HayvanSahibi)
        {
            return hedefDurum == RandevuDurumu.IptalEdildi && mevcutDurum == RandevuDurumu.Bekliyor
                ? (true, null)
                : (false, "Yalnızca 'Bekliyor' durumundaki randevular iptal edilebilir.");
        }

        if (hedefDurum == RandevuDurumu.IptalEdildi)
        {
            return !muayeneNotuKaydiMi && mevcutDurum is RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi
                ? (true, null)
                : (false, "Yalnızca 'Bekliyor' veya 'Onaylandı' durumundaki randevular iptal edilebilir.");
        }

        if (hedefDurum is RandevuDurumu.Onaylandi or RandevuDurumu.Reddedildi)
        {
            return !muayeneNotuKaydiMi && mevcutDurum == RandevuDurumu.Bekliyor
                ? (true, null)
                : (false, "Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir veya reddedilebilir.");
        }

        if (hedefDurum == RandevuDurumu.Tamamlandi)
        {
            if (!muayeneNotuKaydiMi)
            {
                return (false, "Randevu yalnızca muayene notu kaydedildiğinde tamamlanabilir.");
            }

            return mevcutDurum == RandevuDurumu.Onaylandi
                ? (true, null)
                : (false, "Yalnızca 'Onaylandı' durumundaki randevular için muayene notu kaydedilebilir.");
        }

        return (false, "Geçersiz randevu durum geçişi.");
    }
}
