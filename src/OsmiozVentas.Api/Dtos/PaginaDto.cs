namespace OsmiozVentas.Api.Dtos;

/// <param name="Total">Elementos que cumplen el filtro en todas las páginas.</param>
public record PaginaDto<T>(List<T> Items, int Pagina, int Tamano, int Total);
