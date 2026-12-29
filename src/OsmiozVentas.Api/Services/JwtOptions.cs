using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace OsmiozVentas.Api.Services;

public class JwtOptions
{
    public const string Seccion = "Jwt";

    /// <summary>HMAC-SHA256 necesita al menos 32 bytes.</summary>
    public const int BytesMinimosClave = 32;

    public string Emisor { get; set; } = "";
    public string Audiencia { get; set; } = "";
    public int MinutosVigencia { get; set; }

    /// <summary>Secreto: se configura con user-secrets o variables de entorno, nunca en appsettings.</summary>
    public string Clave { get; set; } = "";

    public SymmetricSecurityKey ClaveFirma() => new(Encoding.UTF8.GetBytes(Clave));
}
