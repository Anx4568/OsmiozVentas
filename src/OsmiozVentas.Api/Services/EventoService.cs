using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OsmiozVentas.Api.Data;
using OsmiozVentas.Api.Dtos;

namespace OsmiozVentas.Api.Services;

public enum ResultadoEdicion { Guardado, NoExiste, FechaPasada, CapacidadInsuficiente }

/// <param name="Vendidas">Solo tiene valor si la capacidad pedida es menor que lo vendido.</param>
public record EdicionEvento(ResultadoEdicion Resultado, int? Vendidas = null);

public class EventoService(VentasDbContext db)
{
    // EF Core traduce la suma a SQL: el cupo se calcula en la base, no en memoria.
    private static readonly Expression<Func<Evento, EventoDto>> ADto = e => new EventoDto(
        e.Id,
        e.Nombre,
        e.FechaEvento,
        e.PrecioEntrada,
        e.CapacidadTotal,
        e.Ventas.Where(v => v.Estado == EstadosVenta.Registrada).Sum(v => v.Cantidad),
        e.CapacidadTotal - e.Ventas.Where(v => v.Estado == EstadosVenta.Registrada).Sum(v => v.Cantidad),
        e.Activo);

    // CI_AI: ignora mayúsculas y tildes, para que "musica" encuentre "Música".
    private const string SinTildes = "Latin1_General_CI_AI";

    /// <summary>
    /// Primero los próximos, del más cercano al más lejano; al final los pasados.
    /// El filtro, el orden y la página se resuelven en SQL (WHERE, ORDER BY, OFFSET/FETCH).
    /// </summary>
    public async Task<PaginaDto<EventoDto>> ListarAsync(FiltroEventos filtro, CancellationToken ct)
    {
        var consulta = db.Eventos.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Nombre))
        {
            var nombre = filtro.Nombre.Trim();
            consulta = consulta.Where(e => EF.Functions.Collate(e.Nombre, SinTildes).Contains(nombre));
        }
        if (filtro.Desde is { } desde)
            consulta = consulta.Where(e => e.FechaEvento >= desde);
        if (filtro.Hasta is { } hasta)
            consulta = consulta.Where(e => e.FechaEvento < hasta);

        var total = await consulta.CountAsync(ct);
        var eventos = await consulta
            .OrderBy(e => e.FechaEvento <= DateTime.UtcNow)
            .ThenBy(e => e.FechaEvento)
            .ThenBy(e => e.Id)
            .Skip((filtro.Pagina - 1) * filtro.Tamano)
            .Take(filtro.Tamano)
            .Select(ADto)
            .ToListAsync(ct);

        return new PaginaDto<EventoDto>(eventos, filtro.Pagina, filtro.Tamano, total);
    }

    public Task<EventoDto?> ObtenerAsync(int id, CancellationToken ct) =>
        db.Eventos.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(ADto)
            .SingleOrDefaultAsync(ct);

    /// <returns>El Id del evento, o null si la fecha ya pasó.</returns>
    public async Task<int?> CrearAsync(GuardarEventoRequest request, CancellationToken ct)
    {
        if (request.FechaEvento <= DateTimeOffset.UtcNow)
            return null;

        var evento = new Evento { Nombre = request.Nombre, Activo = true };
        Copiar(request, evento);
        db.Eventos.Add(evento);
        await db.SaveChangesAsync(ct);
        return evento.Id;
    }

    /// <summary>
    /// Bloquea la fila del evento igual que usp_RegistrarVenta. Sin ese bloqueo, una venta podría
    /// entrar entre la comprobación de lo vendido y el guardado de una capacidad menor.
    /// </summary>
    public async Task<EdicionEvento> EditarAsync(int id, GuardarEventoRequest request, CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        var evento = await db.Eventos
            .FromSql($"SELECT * FROM dbo.Eventos WITH (UPDLOCK, HOLDLOCK) WHERE Id = {id}")
            .SingleOrDefaultAsync(ct);
        if (evento is null)
            return new EdicionEvento(ResultadoEdicion.NoExiste);

        // Un evento ya realizado se puede corregir, pero no mover a otra fecha pasada.
        var cambiaFecha = Math.Abs((request.FechaEvento.UtcDateTime - evento.FechaEvento).TotalMinutes) >= 1;
        if (cambiaFecha && request.FechaEvento <= DateTimeOffset.UtcNow)
            return new EdicionEvento(ResultadoEdicion.FechaPasada);

        var vendidas = await db.Ventas
            .Where(v => v.EventoId == id && v.Estado == EstadosVenta.Registrada)
            .SumAsync(v => v.Cantidad, ct);
        if (request.CapacidadTotal < vendidas)
            return new EdicionEvento(ResultadoEdicion.CapacidadInsuficiente, vendidas);

        Copiar(request, evento);
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
        return new EdicionEvento(ResultadoEdicion.Guardado);
    }

    /// <returns>false si el evento no existe.</returns>
    public async Task<bool> CambiarEstadoAsync(int id, bool activo, CancellationToken ct) =>
        await db.Eventos.Where(e => e.Id == id)
            .ExecuteUpdateAsync(cambios => cambios.SetProperty(e => e.Activo, activo), ct) == 1;

    private static void Copiar(GuardarEventoRequest request, Evento evento)
    {
        evento.Nombre = request.Nombre.Trim();
        evento.FechaEvento = request.FechaEvento.UtcDateTime;
        evento.PrecioEntrada = request.PrecioEntrada;
        evento.CapacidadTotal = request.CapacidadTotal;
    }
}
