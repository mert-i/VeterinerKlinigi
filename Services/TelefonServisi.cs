using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Services;

// Telefon numaralarını normalleştirip HayvanSahibi ve Veteriner tablolarında bellekte benzersizlik kontrolü yapar.
public class TelefonServisi(UygulamaDbContext dbContext) : ITelefonServisi
{
    public string NormalizeEt(string? telefon)
    {
        if (string.IsNullOrWhiteSpace(telefon))
        {
            return string.Empty;
        }

        var rakamlar = new string(telefon.Where(char.IsDigit).ToArray()).TrimStart('0');
        if (rakamlar.Length > 10 && rakamlar.StartsWith("90", StringComparison.Ordinal))
        {
            rakamlar = rakamlar[2..].TrimStart('0');
        }

        return rakamlar.Length > 10 ? rakamlar[^10..] : rakamlar;
    }

    public async Task<bool> TelefonBaskasindaKayitliMiAsync(
        string telefon,
        int? haricHayvanSahibiId = null,
        int? haricVeterinerId = null)
    {
        var normalizeTelefon = NormalizeEt(telefon);
        if (string.IsNullOrEmpty(normalizeTelefon))
        {
            return false;
        }

        // Normalleştirilmiş telefon karşılaştırması SQLite uyumluluğu için bellekte yapılır.
        var sahipTelefonlari = await dbContext.HayvanSahipleri
            .AsNoTracking()
            .Where(s => !haricHayvanSahibiId.HasValue || s.Id != haricHayvanSahibiId.Value)
            .Select(s => s.Telefon)
            .ToListAsync();

        if (sahipTelefonlari.Any(t => NormalizeEt(t) == normalizeTelefon))
        {
            return true;
        }

        var veterinerTelefonlari = await dbContext.Veterinerler
            .AsNoTracking()
            .Where(v => !haricVeterinerId.HasValue || v.Id != haricVeterinerId.Value)
            .Select(v => v.Telefon)
            .ToListAsync();

        return veterinerTelefonlari.Any(t => NormalizeEt(t) == normalizeTelefon);
    }
}
