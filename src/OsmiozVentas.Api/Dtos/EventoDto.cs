namespace OsmiozVentas.Api.Dtos;

/// <param name="FechaEvento">Fecha y hora en UTC.</param>
/// <param name="Vendidas">Entradas de ventas registradas; las anuladas no cuentan.</param>
/// <param name="Disponibles">Capacidad total menos vendidas.</param>
public record EventoDto(
    int Id,
    string Nombre,
    DateTime FechaEvento,
    decimal PrecioEntrada,
    int CapacidadTotal,
    int Vendidas,
    int Disponibles,
    bool Activo);
