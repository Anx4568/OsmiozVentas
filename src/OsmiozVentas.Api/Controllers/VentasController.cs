using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OsmiozVentas.Api.Data;
using OsmiozVentas.Api.Dtos;
using OsmiozVentas.Api.Services;

namespace OsmiozVentas.Api.Controllers;

[ApiController]
[Route("api/ventas")]
[Authorize(Roles = $"{Roles.Admin},{Roles.Vendedor}")]
public class VentasController(VentaService ventas, ILogger<VentasController> logger) : ControllerBase
{
    private int UsuarioId => int.Parse(User.FindFirst("sub")!.Value);

    /// <summary>El Admin ve todas las ventas; el Vendedor, solo las suyas.</summary>
    private int? FiltroVendedor => User.IsInRole(Roles.Admin) ? null : UsuarioId;

    /// <summary>Registra una venta a nombre del vendedor del token. Solo Vendedor.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Vendedor)]
    [ProducesResponseType<VentaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VentaDto>> Registrar(RegistrarVentaRequest request, CancellationToken ct)
    {
        var registro = await ventas.RegistrarAsync(request, UsuarioId, ct);

        if (registro.Resultado == ResultadoVenta.Registrada)
        {
            logger.LogInformation("Venta {VentaId} registrada: {Cantidad} entradas del evento {EventoId}, vendedor {VendedorId}",
                registro.VentaId, request.Cantidad, request.EventoId, UsuarioId);
            var venta = await ventas.ObtenerAsync(registro.VentaId!.Value, UsuarioId, ct);
            return CreatedAtAction(nameof(Obtener), new { id = venta!.Id }, venta);
        }

        logger.LogWarning("Venta rechazada por {Motivo}: {Cantidad} entradas del evento {EventoId}, vendedor {VendedorId}",
            registro.Resultado, request.Cantidad, request.EventoId, UsuarioId);

        var (codigo, motivo) = registro.Resultado switch
        {
            ResultadoVenta.EventoNoExiste => (StatusCodes.Status404NotFound, "El evento no existe."),
            ResultadoVenta.EventoInactivo => (StatusCodes.Status409Conflict, "El evento está inactivo."),
            ResultadoVenta.EventoPasado => (StatusCodes.Status409Conflict, "El evento ya se realizó."),
            ResultadoVenta.SinCupo => (StatusCodes.Status409Conflict, MensajeSinCupo(registro.Disponibles!.Value)),
            ResultadoVenta.CantidadInvalida => (StatusCodes.Status400BadRequest, "La cantidad debe ser al menos 1."),
            _ => throw new InvalidOperationException($"Resultado de venta desconocido: {registro.Resultado}")
        };
        return Problem(statusCode: codigo, title: motivo);
    }

    /// <summary>Lista las ventas: el Vendedor ve las suyas y el Admin, todas.</summary>
    [HttpGet]
    [ProducesResponseType<List<VentaDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VentaDto>>> Listar(CancellationToken ct) =>
        await ventas.ListarAsync(FiltroVendedor, ct);

    /// <summary>Devuelve una venta. Una ajena responde 404, igual que si no existiera.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<VentaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VentaDto>> Obtener(int id, CancellationToken ct)
    {
        var venta = await ventas.ObtenerAsync(id, FiltroVendedor, ct);
        return venta is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "La venta no existe.")
            : venta;
    }

    /// <summary>Anula una venta y devuelve sus entradas al cupo; la venta no se borra. Solo Admin.</summary>
    [HttpPost("{id:int}/anulacion")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<VentaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VentaDto>> Anular(int id, CancellationToken ct)
    {
        var anulada = await ventas.AnularAsync(id, UsuarioId, ct);
        var venta = await ventas.ObtenerAsync(id, FiltroVendedor, ct);

        if (venta is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "La venta no existe.");

        if (!anulada)
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "La venta ya estaba anulada.");

        logger.LogInformation("Venta {VentaId} anulada por el admin {AdminId}", id, UsuarioId);
        return venta;
    }

    private static string MensajeSinCupo(int disponibles) => disponibles switch
    {
        0 => "Las entradas están agotadas.",
        1 => "Solo queda 1 entrada disponible.",
        _ => $"Solo quedan {disponibles} entradas disponibles."
    };
}
