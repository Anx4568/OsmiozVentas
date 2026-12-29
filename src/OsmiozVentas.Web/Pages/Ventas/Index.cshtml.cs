using Microsoft.AspNetCore.Mvc.RazorPages;
using OsmiozVentas.Web.Api;

namespace OsmiozVentas.Web.Pages.Ventas;

public class IndexModel(ApiClient api) : PageModel
{
    public List<VentaDto>? Ventas { get; private set; }

    /// <summary>Las que cuentan en el resumen: las anuladas devolvieron sus entradas.</summary>
    public List<VentaDto> Registradas => Ventas?.Where(v => !v.Anulada).ToList() ?? [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        var ventas = await api.VentasAsync(ct);
        Ventas = ventas.Valor;
        ViewData["Error"] = ventas.Error;
    }
}
