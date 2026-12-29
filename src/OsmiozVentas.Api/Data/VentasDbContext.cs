using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace OsmiozVentas.Api.Data;

/// <summary>El esquema lo definen los scripts de /database; aquí solo se mapea.</summary>
public class VentasDbContext(DbContextOptions<VentasDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Evento> Eventos => Set<Evento>();
    public DbSet<Venta> Ventas => Set<Venta>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Evento>().Property(e => e.PrecioEntrada).HasPrecision(10, 2);
        modelBuilder.Entity<Venta>().Property(v => v.ImporteTotal).HasPrecision(18, 2);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<DateTime>().HaveConversion<FechaUtcConverter>();

    /// <summary>
    /// DATETIME2 no guarda zona horaria. Marcar las fechas como UTC al leerlas hace que
    /// el JSON lleve la "Z" y el cliente pueda convertirlas a su hora local.
    /// </summary>
    private sealed class FechaUtcConverter() : ValueConverter<DateTime, DateTime>(
        fecha => fecha,
        fecha => DateTime.SpecifyKind(fecha, DateTimeKind.Utc));
}
