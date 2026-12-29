using System.ComponentModel.DataAnnotations;

namespace OsmiozVentas.Api.Dtos;

/// <summary>
/// Solo lo que el cliente puede decidir. El importe lo calcula el servidor y el vendedor
/// sale del token: si el cliente los envía, se ignoran porque aquí no existen.
/// </summary>
public record RegistrarVentaRequest(
    [Range(1, int.MaxValue, ErrorMessage = "Indica el evento.")] int EventoId,
    [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser al menos 1.")] int Cantidad);

/// <param name="FechaVenta">Fecha y hora en UTC.</param>
/// <param name="Estado">Registrada o Anulada.</param>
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
    DateTime? FechaAnulacion);
