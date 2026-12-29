using Microsoft.AspNetCore.Mvc.RazorPages;
using OsmiozVentas.Web.Api;

namespace OsmiozVentas.Web.Pages.Ventas;

public class TicketModel(ApiClient api) : PageModel
{
    public VentaDto? Venta { get; private set; }

    public async Task OnGetAsync(int id, CancellationToken ct)
    {
        var venta = await api.VentaAsync(id, ct);
        Venta = venta.Valor;
        ViewData["Error"] = venta.Error;
    }
}
