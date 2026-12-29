namespace OsmiozVentas.Api.Data;

public class Venta
{
    public int Id { get; set; }
    public int EventoId { get; set; }
    public Evento Evento { get; set; } = null!;
    public int VendedorId { get; set; }
    public Usuario Vendedor { get; set; } = null!;
    public int Cantidad { get; set; }
    public decimal ImporteTotal { get; set; }
    public DateTime FechaVenta { get; set; }
    public required string Estado { get; set; }
    public DateTime? FechaAnulacion { get; set; }
    public int? AnuladaPorId { get; set; }
}

/// <summary>Valores admitidos por CK_Ventas_Estado.</summary>
public static class EstadosVenta
{
    public const string Registrada = "Registrada";
    public const string Anulada = "Anulada";
}
