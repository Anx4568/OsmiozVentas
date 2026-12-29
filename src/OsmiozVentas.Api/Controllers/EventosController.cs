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
    [ProducesResponseType<List<EventoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<EventoDto>>> Listar(CancellationToken ct) =>
        await eventos.ListarAsync(ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<EventoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventoDto>> Obtener(int id, CancellationToken ct)
    {
        var evento = await eventos.ObtenerAsync(id, ct);
        return evento is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "El evento no existe.")
            : evento;
    }
}
