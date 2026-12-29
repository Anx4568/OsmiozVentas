using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OsmiozVentas.Api.Data;
using OsmiozVentas.Api.Dtos;
using OsmiozVentas.Api.Services;

namespace OsmiozVentas.Api.Controllers;

[ApiController]
[Route("api/eventos")]
[Authorize(Roles = $"{Roles.Admin},{Roles.Vendedor}")]
public class EventosController(EventoService eventos) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PaginaDto<EventoDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginaDto<EventoDto>>> Listar([FromQuery] FiltroEventos filtro, CancellationToken ct) =>
        await eventos.ListarAsync(filtro, ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<EventoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventoDto>> Obtener(int id, CancellationToken ct)
    {
        var evento = await eventos.ObtenerAsync(id, ct);
        return evento is null
            ? NoExiste()
            : evento;
    }

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<EventoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EventoDto>> Crear(GuardarEventoRequest request, CancellationToken ct)
    {
        var id = await eventos.CrearAsync(request, ct);
        return id is null
            ? FechaPasada()
            : CreatedAtAction(nameof(Obtener), new { id }, await eventos.ObtenerAsync(id.Value, ct));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType<EventoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EventoDto>> Editar(int id, GuardarEventoRequest request, CancellationToken ct)
    {
        var edicion = await eventos.EditarAsync(id, request, ct);
        return edicion.Resultado switch
        {
            ResultadoEdicion.Guardado => (await eventos.ObtenerAsync(id, ct))!,
            ResultadoEdicion.FechaPasada => FechaPasada(),
            ResultadoEdicion.CapacidadInsuficiente => Problem(statusCode: StatusCodes.Status409Conflict,
                title: $"La capacidad no puede ser menor que las entradas ya vendidas ({edicion.Vendidas})."),
            _ => NoExiste()
        };
    }

    /// <summary>Activa o desactiva. Los eventos no se borran porque sus ventas los necesitan.</summary>
    [HttpPatch("{id:int}/estado")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(int id, CambiarEstadoRequest request, CancellationToken ct) =>
        await eventos.CambiarEstadoAsync(id, request.Activo!.Value, ct) ? NoContent() : NoExiste();

    private ObjectResult NoExiste() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "El evento no existe.");

    private ActionResult FechaPasada()
    {
        ModelState.AddModelError(nameof(GuardarEventoRequest.FechaEvento), "La fecha del evento debe ser futura.");
        return ValidationProblem();
    }
}
