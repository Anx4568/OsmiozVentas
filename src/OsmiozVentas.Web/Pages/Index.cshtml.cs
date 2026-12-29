using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OsmiozVentas.Web.Api;

namespace OsmiozVentas.Web.Pages;

[BindProperties(SupportsGet = true)]
public class IndexModel(ApiClient api) : PageModel
{
    public string? Nombre { get; set; }
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
    public int Pagina { get; set; } = 1;

    [BindNever]
    public PaginaDto<EventoDto>? Eventos { get; private set; }

    public bool HayFiltros => !string.IsNullOrWhiteSpace(Nombre) || Desde is not null || Hasta is not null;

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (Desde > Hasta)
        {
            ViewData["Error"] = "La fecha «Desde» no puede ser posterior a «Hasta».";
            return Page();
        }

        // El usuario elige días de Lima, ambos incluidos; la API recibe instantes UTC y excluye el final.
        var hastaExcluido = Hasta == DateOnly.MaxValue ? null : Hasta?.AddDays(1);
        var eventos = await api.EventosAsync(Nombre, InicioDelDia(Desde), InicioDelDia(hastaExcluido), Math.Max(1, Pagina), ct);
        Eventos = eventos.Valor;
        ViewData["Error"] = eventos.Error;

        // Por ejemplo, una dirección guardada cuando había más páginas.
        return Eventos is { Items.Count: 0, Total: > 0 } ? Redirect(UrlPagina(Eventos.Paginas)) : Page();
    }

    public string UrlPagina(int pagina) => Url.Page("/Index", new
    {
        Nombre,
        Desde = Desde?.ToString("yyyy-MM-dd"),
        Hasta = Hasta?.ToString("yyyy-MM-dd"),
        pagina
    })!;

    private static DateTime? InicioDelDia(DateOnly? dia) =>
        dia is null ? null : Formato.DesdeLima(dia.Value.ToDateTime(TimeOnly.MinValue));
}
