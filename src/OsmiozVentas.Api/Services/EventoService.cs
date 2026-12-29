using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OsmiozVentas.Api.Data;
using OsmiozVentas.Api.Dtos;

namespace OsmiozVentas.Api.Services;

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

    /// <summary>Primero los próximos, del más cercano al más lejano; al final los pasados.</summary>
    public Task<List<EventoDto>> ListarAsync(CancellationToken ct) =>
        db.Eventos.AsNoTracking()
            .OrderBy(e => e.FechaEvento <= DateTime.UtcNow)
            .ThenBy(e => e.FechaEvento)
            .ThenBy(e => e.Id)
            .Select(ADto)
            .ToListAsync(ct);

    public Task<EventoDto?> ObtenerAsync(int id, CancellationToken ct) =>
        db.Eventos.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(ADto)
            .SingleOrDefaultAsync(ct);
}
