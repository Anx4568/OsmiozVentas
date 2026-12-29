using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OsmiozVentas.Api.Data;
using OsmiozVentas.Api.Dtos;

namespace OsmiozVentas.Api.Services;

public class AuthService(VentasDbContext db, IPasswordHasher<Usuario> hasher, IOptions<JwtOptions> jwt)
{
    /// <summary>Devuelve null si el usuario no existe o la contraseña no coincide.</summary>
    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var usuario = await db.Usuarios.AsNoTracking()
            .SingleOrDefaultAsync(u => u.NombreUsuario == request.NombreUsuario, ct);

        if (usuario is null ||
            hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            return null;
        }

        var expira = DateTime.UtcNow.AddMinutes(jwt.Value.MinutosVigencia);
        return new LoginResponse(CrearToken(usuario, expira), expira, usuario.NombreCompleto, usuario.Rol);
    }

    private string CrearToken(Usuario usuario, DateTime expira) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Value.Emisor,
            Audience = jwt.Value.Audiencia,
            Expires = expira,
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", usuario.Id.ToString()),
                new Claim("name", usuario.NombreUsuario),
                new Claim("role", usuario.Rol)
            ]),
            SigningCredentials = new SigningCredentials(jwt.Value.ClaveFirma(), SecurityAlgorithms.HmacSha256)
        });
}
