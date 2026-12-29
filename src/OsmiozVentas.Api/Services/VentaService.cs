using System.Data;
using System.Linq.Expressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OsmiozVentas.Api.Data;
using OsmiozVentas.Api.Dtos;

namespace OsmiozVentas.Api.Services;

/// <summary>Valores de @Resultado en dbo.usp_RegistrarVenta.</summary>
public enum ResultadoVenta
{
    Registrada = 0,
    EventoNoExiste = 1,
    EventoInactivo = 2,
    EventoPasado = 3,
    SinCupo = 4,
    CantidadInvalida = 5
}

/// <param name="VentaId">Solo tiene valor si la venta se registró.</param>
/// <param name="Disponibles">Entradas que quedan; null si el evento no existe.</param>
public record RegistroVenta(ResultadoVenta Resultado, int? VentaId, int? Disponibles);

public class VentaService(VentasDbContext db)
{
    private static readonly Expression<Func<Venta, VentaDto>> ADto = v => new VentaDto(
        v.Id,
        v.EventoId,
        v.Evento.Nombre,
        v.Evento.FechaEvento,
        v.Vendedor.NombreCompleto,
        v.Cantidad,
        v.ImporteTotal,
        v.FechaVenta,
        v.Estado,
        v.FechaAnulacion);

    /// <summary>
    /// Llama al stored procedure con parámetros tipados, sin SQL dinámico. El control de cupo
    /// ocurre allí, dentro de una transacción que bloquea la fila del evento.
    /// </summary>
    public async Task<RegistroVenta> RegistrarAsync(RegistrarVentaRequest request, int vendedorId, CancellationToken ct)
    {
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            await using var comando = (SqlCommand)db.Database.GetDbConnection().CreateCommand();
            comando.CommandText = "dbo.usp_RegistrarVenta";
            comando.CommandType = CommandType.StoredProcedure;
            comando.Parameters.Add("@EventoId", SqlDbType.Int).Value = request.EventoId;
            comando.Parameters.Add("@VendedorId", SqlDbType.Int).Value = vendedorId;
            comando.Parameters.Add("@Cantidad", SqlDbType.Int).Value = request.Cantidad;

            var resultado = comando.Parameters.Add("@Resultado", SqlDbType.Int);
            var ventaId = comando.Parameters.Add("@VentaId", SqlDbType.Int);
            var disponibles = comando.Parameters.Add("@Disponibles", SqlDbType.Int);
            resultado.Direction = ventaId.Direction = disponibles.Direction = ParameterDirection.Output;

            await comando.ExecuteNonQueryAsync(ct);

            // Un NULL de SQL llega como DBNull y "as int?" lo convierte en null.
            return new RegistroVenta((ResultadoVenta)(int)resultado.Value, ventaId.Value as int?, disponibles.Value as int?);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    /// <summary>
    /// Anula la venta solo si sigue registrada. La condición y el cambio van en un único UPDATE,
    /// así que dos anulaciones simultáneas no pueden tener éxito a la vez. Las entradas vuelven
    /// al cupo solas porque este solo cuenta las ventas registradas.
    /// </summary>
    /// <returns>false si la venta no existe o ya estaba anulada.</returns>
    public async Task<bool> AnularAsync(int id, int adminId, CancellationToken ct)
    {
        var filas = await db.Ventas
            .Where(v => v.Id == id && v.Estado == EstadosVenta.Registrada)
            .ExecuteUpdateAsync(cambios => cambios
                .SetProperty(v => v.Estado, EstadosVenta.Anulada)
                .SetProperty(v => v.FechaAnulacion, DateTime.UtcNow)
                .SetProperty(v => v.AnuladaPorId, adminId), ct);
        return filas == 1;
    }

    /// <param name="vendedorId">Limita a las ventas de ese vendedor; null devuelve todas.</param>
    public Task<List<VentaDto>> ListarAsync(int? vendedorId, CancellationToken ct) =>
        Visibles(vendedorId)
            .OrderByDescending(v => v.FechaVenta)
            .ThenByDescending(v => v.Id)
            .Select(ADto)
            .ToListAsync(ct);

    /// <param name="vendedorId">Si la venta es de otro vendedor devuelve null, igual que si no existiera.</param>
    public Task<VentaDto?> ObtenerAsync(int id, int? vendedorId, CancellationToken ct) =>
        Visibles(vendedorId)
            .Where(v => v.Id == id)
            .Select(ADto)
            .SingleOrDefaultAsync(ct);

    private IQueryable<Venta> Visibles(int? vendedorId) =>
        db.Ventas.AsNoTracking().Where(v => vendedorId == null || v.VendedorId == vendedorId);
}
