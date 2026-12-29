namespace OsmiozVentas.Web.Api;

// Contratos de la API vistos desde la web. No se comparte ensamblado con el backend
// para que ambos puedan evolucionar y desplegarse por separado.

public record LoginResponse(string Token, DateTime ExpiraEn, string NombreCompleto, string Rol);

public record EventoDto(
    int Id,
    string Nombre,
    DateTime FechaEvento,
    decimal PrecioEntrada,
    int CapacidadTotal,
    int Vendidas,
    int Disponibles,
    bool Activo)
{
    public EstadoEvento Estado =>
        FechaEvento <= DateTime.UtcNow ? EstadoEvento.Finalizado
        : !Activo ? EstadoEvento.Inactivo
        : Disponibles == 0 ? EstadoEvento.Agotado
        : EstadoEvento.EnVenta;

    public string EstadoTexto => Estado == EstadoEvento.EnVenta ? "En venta" : Estado.ToString();
}

public record PaginaDto<T>(List<T> Items, int Pagina, int Tamano, int Total)
{
    public int Paginas => (Total + Tamano - 1) / Tamano;
}

public record GuardarEventoRequest(string Nombre, DateTime FechaEvento, decimal PrecioEntrada, int CapacidadTotal);

public enum EstadoEvento { EnVenta, Agotado, Inactivo, Finalizado }

public record VentaDto(
    int Id,
    int EventoId,
    string Evento,
    DateTime FechaEvento,
    string Vendedor,
    int Cantidad,
    decimal ImporteTotal,
    DateTime FechaVenta,
    string Estado,
    DateTime? FechaAnulacion)
{
    public bool Anulada => Estado == "Anulada";
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Vendedor = "Vendedor";
}
