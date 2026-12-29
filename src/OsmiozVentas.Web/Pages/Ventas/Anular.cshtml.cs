using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OsmiozVentas.Web.Api;

namespace OsmiozVentas.Web.Pages.Ventas;

public class AnularModel(ApiClient api) : PageModel
{
    public VentaDto? Venta { get; private set; }

    public Task OnGetAsync(int id, CancellationToken ct) => CargarVentaAsync(id, ct);

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken ct)
    {
        var anulada = await api.AnularAsync(id, ct);
        if (anulada.Ok)
        {
            TempData["Exito"] = $"Venta {Formato.Serie(id)} anulada. Volvieron al cupo: {Formato.Entradas(anulada.Valor!.Cantidad)}.";
            return RedirectToPage("/Ventas/Ticket", new { id });
        }

        await CargarVentaAsync(id, ct);
        ViewData["Error"] = anulada.Error;
        return Page();
    }

    private async Task CargarVentaAsync(int id, CancellationToken ct)
    {
        var venta = await api.VentaAsync(id, ct);
        Venta = venta.Valor;
        ViewData["Error"] = venta.Error;
    }
}
