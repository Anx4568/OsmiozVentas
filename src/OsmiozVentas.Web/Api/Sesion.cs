using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace OsmiozVentas.Web.Api;

/// <summary>
/// El JWT se guarda dentro de la cookie de sesión, que ASP.NET Core cifra y marca HttpOnly:
/// el JavaScript de la página nunca puede leerlo.
/// </summary>
public static class Sesion
{
    private const string ClaimToken = "access_token";

    public static Task IniciarAsync(HttpContext contexto, LoginResponse login)
    {
        var identidad = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, login.NombreCompleto),
            new Claim(ClaimTypes.Role, login.Rol),
            new Claim(ClaimToken, login.Token)
        ], CookieAuthenticationDefaults.AuthenticationScheme);

        return contexto.SignInAsync(new ClaimsPrincipal(identidad),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = login.ExpiraEn });
    }

    public static string? Token(HttpContext? contexto) => contexto?.User.FindFirstValue(ClaimToken);
}

/// <summary>Añade el token del usuario actual a cada llamada a la API.</summary>
public class TokenHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (Sesion.Token(accessor.HttpContext) is { } token)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return base.SendAsync(request, ct);
    }
}
