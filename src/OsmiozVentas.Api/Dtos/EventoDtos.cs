using System.ComponentModel.DataAnnotations;

namespace OsmiozVentas.Api.Dtos;

/// <param name="FechaEvento">Fecha y hora en UTC.</param>
/// <param name="Vendidas">Entradas de ventas registradas; las anuladas no cuentan.</param>
/// <param name="Disponibles">Capacidad total menos vendidas.</param>
public record EventoDto(
    int Id,
    string Nombre,
    DateTime FechaEvento,
    decimal PrecioEntrada,
    int CapacidadTotal,
    int Vendidas,
    int Disponibles,
    bool Activo);

/// <param name="FechaEvento">Incluye la zona horaria; se guarda en UTC.</param>
public record GuardarEventoRequest(
    [Required(ErrorMessage = "Escribe el nombre del evento.")]
    [StringLength(150, ErrorMessage = "El nombre admite hasta 150 caracteres.")]
    string Nombre,

    DateTimeOffset FechaEvento,

    [Range(0, 99_999_999.99, ErrorMessage = "El precio debe estar entre 0 y 99,999,999.99.")]
    decimal PrecioEntrada,

    [Range(1, 1_000_000, ErrorMessage = "La capacidad debe estar entre 1 y 1,000,000.")]
    int CapacidadTotal) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // La columna guarda dos decimales: mejor avisar que redondear en silencio.
        if (decimal.Round(PrecioEntrada, 2) != PrecioEntrada)
            yield return new ValidationResult("El precio admite hasta dos decimales.", [nameof(PrecioEntrada)]);
    }
}

public record CambiarEstadoRequest([Required(ErrorMessage = "Indica si el evento queda activo.")] bool? Activo);

/// <summary>Filtros opcionales de la consulta de eventos. Las fechas son UTC.</summary>
public class FiltroEventos : IValidatableObject
{
    /// <summary>Parte del nombre, sin distinguir mayúsculas ni tildes.</summary>
    [StringLength(150, ErrorMessage = "El nombre admite hasta 150 caracteres.")]
    public string? Nombre { get; set; }

    /// <summary>Incluye los eventos de este instante en adelante.</summary>
    public DateTime? Desde { get; set; }

    /// <summary>Límite final, sin incluirlo.</summary>
    public DateTime? Hasta { get; set; }

    [Range(1, 1_000_000, ErrorMessage = "La página debe ser 1 o mayor.")]
    public int Pagina { get; set; } = 1;

    [Range(1, 50, ErrorMessage = "El tamaño de página debe estar entre 1 y 50.")]
    public int Tamano { get; set; } = 10;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Desde >= Hasta)
            yield return new ValidationResult("La fecha inicial debe ser anterior a la final.", [nameof(Desde)]);
    }
}
