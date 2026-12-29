using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OsmiozVentas.Api.Dtos;
using OsmiozVentas.Api.Services;

namespace OsmiozVentas.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService auth, ILogger<AuthController> logger) : ControllerBase
{
    /// <summary>Valida las credenciales y devuelve un token JWT.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var respuesta = await auth.LoginAsync(request, ct);

        if (respuesta is not null)
            return respuesta;

        // Sin el usuario escrito: a veces se teclea ahí la contraseña por error.
        logger.LogWarning("Inicio de sesión rechazado desde {Ip}", HttpContext.Connection.RemoteIpAddress);

        // Mismo mensaje en ambos casos para no revelar qué usuarios existen.
        return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Usuario o contraseña incorrectos.");
    }
}
