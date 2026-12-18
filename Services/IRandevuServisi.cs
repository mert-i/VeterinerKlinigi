using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Services;

// Randevu uygunluk hesaplama, oluşturma, durum geçişi ve yönetim işlemlerini tanımlar.
public interface IRandevuServisi
{
    Task<IReadOnlyList<UygunSaatDilimiViewModel>> UygunSaatDilimleriniGetirAsync(int veterinerId, DateTime tarih, int hizmetId);

    Task<RandevuIslemSonucu> RandevuOlusturAsync(string kullaniciId, RandevuAlViewModel model);

    Task<List<RandevuListeOgesiViewModel>> SahipRandevulariniGetirAsync(string kullaniciId);

    Task<RandevuOnayViewModel?> SahipRandevuOnayGetirAsync(int randevuId, string kullaniciId);

    Task<RandevuIslemSonucu> SahipRandevuIptalEtAsync(int randevuId, string kullaniciId);

    Task<(bool VeterinerBulundu, List<RandevuListeOgesiViewModel> Randevular)> VeterinerRandevulariniGetirAsync(string kullaniciId);

    Task<RandevuIslemSonucu> VeterinerRandevuDurumGuncelleAsync(int randevuId, string kullaniciId, RandevuDurumu yeniDurum);

    Task<List<RandevuListeOgesiViewModel>> AdminRandevulariniGetirAsync(
        RandevuDurumu? durum,
        int? veterinerId,
        DateTime? baslangicTarihi,
        DateTime? bitisTarihi);

    Task<RandevuOnayViewModel?> AdminRandevuOnayGetirAsync(int randevuId);

    Task<RandevuIslemSonucu> AdminRandevuIptalEtAsync(int randevuId);

    Task<RandevuIslemSonucu> AdminRandevuSilAsync(int randevuId);

    Task<MuayeneNotuFormViewModel?> VeterinerMuayeneNotuFormGetirAsync(int randevuId, string kullaniciId);

    Task<RandevuIslemSonucu> VeterinerMuayeneNotuKaydetAsync(int randevuId, string kullaniciId, MuayeneNotuFormViewModel model);

    Task<MuayeneNotuDetayViewModel?> SahipMuayeneNotuGetirAsync(int randevuId, string kullaniciId);

    Task<YonetimOzetViewModel> AdminYonetimOzetiniGetirAsync();

    Task<HizmetUygunlukDto> HizmetIcinUygunSaatleriGetirAsync(int hizmetId, DateTime tarih);

    Task<AsiTakvimiDto> SahipEvcilHayvanAsiTakvimiGetirAsync(string kullaniciId, string hayvanAdi);

    Task<RandevuIslemSonucu> HayvanAdiylaRandevuOlusturAsync(
        string kullaniciId,
        string hayvanAdi,
        int hizmetId,
        int veterinerId,
        DateTime tarih,
        TimeSpan saat);

    Task<AdminRandevuDuzenleViewModel?> AdminRandevuDuzenleFormGetirAsync(int randevuId);

    Task<RandevuIslemSonucu> RandevuGuncelleAsync(int randevuId, DateTime yeniTarihSaat);
}

// Servis işlemlerinin başarı, bulunamama ve Türkçe hata mesajı sonucunu taşır.
public class RandevuIslemSonucu
{
    public bool Basarili { get; init; }

    public bool KayitBulunamadi { get; init; }

    public string? HataMesaji { get; init; }

    public int? RandevuId { get; init; }

    public static RandevuIslemSonucu Basari(int? randevuId = null) =>
        new() { Basarili = true, RandevuId = randevuId };

    public static RandevuIslemSonucu Hata(string mesaj) =>
        new() { Basarili = false, HataMesaji = mesaj };

    public static RandevuIslemSonucu Bulunamadi() =>
        new() { Basarili = false, KayitBulunamadi = true };
}
