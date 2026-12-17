using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace VeterinerKlinigi.Security;

// MCP HTTP istemcilerinin cookie olmadan Basic kimlik doğrulaması yapabilmesi için özel işleyici.
// Varsayılan cookie kimlik doğrulamasını etkilemez; yalnızca /mcp politikası tarafından kullanılır.
public class BasicAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    UserManager<IdentityUser> userManager)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SemaAdi = "Basic";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var yetkiBasliklari))
        {
            return AuthenticateResult.NoResult();
        }

        var yetkiBasligi = yetkiBasliklari.ToString();
        if (string.IsNullOrWhiteSpace(yetkiBasligi) ||
            !yetkiBasligi.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var kodluKimlikBilgisi = yetkiBasligi["Basic ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(kodluKimlikBilgisi))
        {
            return AuthenticateResult.Fail("Kimlik doğrulama bilgisi boş olamaz.");
        }

        string cozulmusDeger;
        try
        {
            var baytlar = Convert.FromBase64String(kodluKimlikBilgisi);
            cozulmusDeger = Encoding.UTF8.GetString(baytlar);
        }
        catch (FormatException)
        {
            return AuthenticateResult.Fail("Geçersiz Base64 kimlik doğrulama bilgisi.");
        }

        var ayiracIndeksi = cozulmusDeger.IndexOf(':');
        if (ayiracIndeksi <= 0)
        {
            return AuthenticateResult.Fail("Kimlik doğrulama bilgisi 'eposta:sifre' biçiminde olmalıdır.");
        }

        var eposta = cozulmusDeger[..ayiracIndeksi].Trim();
        var sifre = cozulmusDeger[(ayiracIndeksi + 1)..];

        if (string.IsNullOrWhiteSpace(eposta) || string.IsNullOrEmpty(sifre))
        {
            return AuthenticateResult.Fail("E-posta ve şifre boş olamaz.");
        }

        // Kullanıcı e-posta ile bulunur ve parolası Identity üzerinden doğrulanır; parola loglanmaz.
        var kullanici = await userManager.FindByEmailAsync(eposta);
        if (kullanici is null || !await userManager.CheckPasswordAsync(kullanici, sifre))
        {
            return AuthenticateResult.Fail("Geçersiz e-posta veya şifre.");
        }

        var roller = await userManager.GetRolesAsync(kullanici);
        var talepler = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id),
            new(ClaimTypes.Name, kullanici.UserName ?? kullanici.Email ?? eposta)
        };

        if (!string.IsNullOrWhiteSpace(kullanici.Email))
        {
            talepler.Add(new Claim(ClaimTypes.Email, kullanici.Email));
        }

        foreach (var rol in roller)
        {
            talepler.Add(new Claim(ClaimTypes.Role, rol));
        }

        var kimlik = new ClaimsIdentity(talepler, Scheme.Name);
        var asilKullanici = new ClaimsPrincipal(kimlik);
        var bilet = new AuthenticationTicket(asilKullanici, Scheme.Name);

        return AuthenticateResult.Success(bilet);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        DurumKoduSayfasiniDevreDisiBirak();
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Basic realm=\"VeterinerKlinigiMCP\", charset=\"UTF-8\"";
        return Task.CompletedTask;
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        DurumKoduSayfasiniDevreDisiBirak();
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }

    // MCP uç noktasında 401/403 yanıtlarının MVC HTML hata sayfasına yönlendirilmesini engeller.
    private void DurumKoduSayfasiniDevreDisiBirak()
    {
        var ozellik = Context.Features.Get<IStatusCodePagesFeature>();
        if (ozellik is not null)
        {
            ozellik.Enabled = false;
        }
    }
}
