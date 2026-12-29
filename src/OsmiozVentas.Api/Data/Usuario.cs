namespace OsmiozVentas.Api.Data;

public class Usuario
{
    public int Id { get; set; }
    public required string NombreUsuario { get; set; }
    public required string NombreCompleto { get; set; }
    public required string PasswordHash { get; set; }
    public required string Rol { get; set; }
}

/// <summary>Valores admitidos por CK_Usuarios_Rol.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Vendedor = "Vendedor";
}
