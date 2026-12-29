using Microsoft.EntityFrameworkCore;

namespace OsmiozVentas.Api.Data;

/// <summary>El esquema lo definen los scripts de /database; aquí solo se mapea.</summary>
public class VentasDbContext(DbContextOptions<VentasDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
}
