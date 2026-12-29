namespace OsmiozVentas.Api.Data;

public class Evento
{
    public int Id { get; set; }
    public required string Nombre { get; set; }
    public DateTime FechaEvento { get; set; }
    public decimal PrecioEntrada { get; set; }
    public int CapacidadTotal { get; set; }
    public bool Activo { get; set; }
    public List<Venta> Ventas { get; } = [];
}
