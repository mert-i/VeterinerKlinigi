using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinigi.Helpers;

// ASP.NET Core Identity hata kodlarını Türkçe doğrulama mesajlarına dönüştürür.
public static class IdentityHataCevirici
{
    public static void ModelStateHatalariniEkle(ModelStateDictionary modelState, IdentityResult sonuc)
    {
        foreach (var hata in sonuc.Errors)
        {
            var mesaj = hata.Code switch
            {
                "DuplicateUserName" or "DuplicateEmail" => "Bu e-posta adresiyle zaten bir hesap bulunmaktadır.",
                "InvalidEmail" => "Geçerli bir e-posta adresi giriniz.",
                "PasswordMismatch" => "Mevcut şifreniz hatalı.",
                "PasswordTooShort" => "Şifre en az 3 karakter olmalıdır.",
                "PasswordRequiresDigit" => "Şifre en az bir rakam içermelidir.",
                "PasswordRequiresLower" => "Şifre en az bir küçük harf içermelidir.",
                "PasswordRequiresUpper" => "Şifre en az bir büyük harf içermelidir.",
                "PasswordRequiresNonAlphanumeric" => "Şifre en az bir özel karakter içermelidir.",
                _ => hata.Description
            };

            modelState.AddModelError(string.Empty, mesaj);
        }
    }
}
