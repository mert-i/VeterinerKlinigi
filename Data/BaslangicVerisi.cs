using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinigi.Data;

// Uygulama başlangıcında varsayılan rolleri ve yönetici hesabını güvenli şekilde oluşturur.
public static class BaslangicVerisi
{
    private static readonly string[] VarsayilanRoller = ["Admin", "Veteriner", "HayvanSahibi"];
    private const string AdminEposta = "b231210012@sakarya.edu.tr";
    private const string AdminSifre = "sau";

    public static async Task HazirlaAsync(IServiceProvider serviceProvider)
    {
        var dbContext = serviceProvider.GetRequiredService<UygulamaDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();

        // Bekleyen migration varsa uygular; veritabanı hazırsa işlem yapmaz.
        await dbContext.Database.MigrateAsync();

        // Eksik rolleri sırayla oluşturur.
        foreach (var rolAdi in VarsayilanRoller)
        {
            if (await roleManager.RoleExistsAsync(rolAdi))
            {
                continue;
            }

            var rolSonuc = await roleManager.CreateAsync(new IdentityRole(rolAdi));
            if (!rolSonuc.Succeeded)
            {
                throw new InvalidOperationException(
                    $"'{rolAdi}' rolü oluşturulamadı: {HataMetniOlustur(rolSonuc)}");
            }
        }

        // Tekrar çalışmada kopya oluşmaması için mevcut kullanıcı e-posta ve kullanıcı adıyla aranır.
        var adminKullanici = await userManager.FindByEmailAsync(AdminEposta)
            ?? await userManager.FindByNameAsync(AdminEposta);

        if (adminKullanici is null)
        {
            adminKullanici = new IdentityUser
            {
                UserName = AdminEposta,
                Email = AdminEposta,
                EmailConfirmed = true
            };

            var kullaniciSonuc = await userManager.CreateAsync(adminKullanici, AdminSifre);
            if (!kullaniciSonuc.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Varsayılan yönetici hesabı oluşturulamadı: {HataMetniOlustur(kullaniciSonuc)}");
            }
        }

        if (!await userManager.IsInRoleAsync(adminKullanici, "Admin"))
        {
            var rolAtamaSonuc = await userManager.AddToRoleAsync(adminKullanici, "Admin");
            if (!rolAtamaSonuc.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Varsayılan yöneticiye Admin rolü atanamadı: {HataMetniOlustur(rolAtamaSonuc)}");
            }
        }
    }

    private static string HataMetniOlustur(IdentityResult sonuc) =>
        string.Join("; ", sonuc.Errors.Select(h => $"{h.Code}: {h.Description}"));
}
