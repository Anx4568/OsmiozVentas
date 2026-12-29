using System.ComponentModel.DataAnnotations;

namespace OsmiozVentas.Api.Dtos;

public record LoginRequest(
    [Required(ErrorMessage = "Escribe tu usuario."), StringLength(50)] string NombreUsuario,
    [Required(ErrorMessage = "Escribe tu contraseña."), StringLength(100)] string Password);

public record LoginResponse(string Token, DateTime ExpiraEn, string NombreCompleto, string Rol);
