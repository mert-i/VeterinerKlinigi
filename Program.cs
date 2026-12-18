using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Security;
using VeterinerKlinigi.Services;

var builder = WebApplication.CreateBuilder(args);

// MVC, Identity ve SQLite veritabanı hizmetleri kaydedilir.
builder.Services.AddControllersWithViews();
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    // Admin şifresi ("sau") ve kullanıcı kolaylığı için basitleştirilmiş şifre kuralları.
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
})
    .AddEntityFrameworkStores<UygulamaDbContext>()
    .AddDefaultTokenProviders();

// Yetkisiz veya girişsiz yönlendirmeler için özel MVC hesap yolları tanımlanır.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
});

builder.Services.AddDbContext<UygulamaDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("VarsayilanBaglanti")));

builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<ITelefonServisi, TelefonServisi>();
builder.Services.AddHttpContextAccessor();

// Varsayılan cookie kimlik doğrulaması korunur; Basic şema yalnızca /mcp politikası için eklenir.
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, BasicAuthenticationHandler>(
        BasicAuthenticationHandler.SemaAdi,
        _ => { });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("McpHayvanSahibiPolitikasi", politika =>
    {
        politika.AddAuthenticationSchemes(BasicAuthenticationHandler.SemaAdi);
        politika.RequireAuthenticatedUser();
        politika.RequireRole("HayvanSahibi");
    });

// MCP sunucusu ve bu derlemedeki [McpServerToolType] araçları kaydedilir.
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();

// Uygulama açılırken varsayılan rolleri ve yönetici hesabını oluşturur.
using (var scope = app.Services.CreateScope())
{
    await BaslangicVerisi.HazirlaAsync(scope.ServiceProvider);
}

// Türkçe kültür, tarih/saat ve ondalık ayraçlar için varsayılan olarak kullanılır.
var turkceKultur = new CultureInfo("tr-TR");
var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkceKultur),
    SupportedCultures = [turkceKultur],
    SupportedUICultures = [turkceKultur]
};

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. Uygulama HTTPS güvenliğini zorlar.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRequestLocalization(localizationOptions);
app.UseStatusCodePagesWithReExecute("/Home/DurumKodu", "?kod={0}");
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// /mcp ucu yalnızca Basic kimlik doğrulaması ve HayvanSahibi rolüyle erişilebilir.
app.MapMcp("/mcp").RequireAuthorization("McpHayvanSahibiPolitikasi");

app.Run();
