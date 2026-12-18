namespace VeterinerKlinigi.Services;

// HayvanSahibi ve Veteriner kayıtları genelinde telefon numarası normalleştirme ve benzersizlik kontrolü sağlar.
public interface ITelefonServisi
{
    string NormalizeEt(string? telefon);

    Task<bool> TelefonBaskasindaKayitliMiAsync(
        string telefon,
        int? haricHayvanSahibiId = null,
        int? haricVeterinerId = null);
}
