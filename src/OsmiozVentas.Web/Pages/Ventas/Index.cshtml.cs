using Microsoft.AspNetCore.Mvc.RazorPages;
using OsmiozVentas.Web.Api;

namespace OsmiozVentas.Web.Pages.Ventas;

public class IndexModel(ApiClient api) : PageModel
{
    public List<VentaDto>? Ventas { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        var ventas = await api.VentasAsync(ct);
        Ventas = ventas.Valor;
        ViewData["Error"] = ventas.Error;
    }
}
