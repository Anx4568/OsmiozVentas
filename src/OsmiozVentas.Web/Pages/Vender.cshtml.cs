using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OsmiozVentas.Web.Api;

namespace OsmiozVentas.Web.Pages;

public class VenderModel(ApiClient api) : PageModel
{
    public EventoDto? Evento { get; private set; }

    [BindProperty, Display(Name = "Cantidad de entradas")]
    [Required(ErrorMessage = "Indica cuántas entradas quieres vender.")]
    [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser al menos 1.")]
    public int? Cantidad { get; set; } = 1;

    public Task OnGetAsync(int id, CancellationToken ct) => CargarEventoAsync(id, ct);

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            await CargarEventoAsync(id, ct);
            return Page();
        }

        var venta = await api.VenderAsync(id, Cantidad!.Value, ct);
        if (venta.Ok)
        {
            // Redirigir evita que recargar la página repita la venta.
            TempData["Exito"] = $"Venta registrada: {Formato.Entradas(venta.Valor!.Cantidad)} por {Formato.Soles(venta.Valor.ImporteTotal)}.";
            return RedirectToPage("/Ventas/Ticket", new { id = venta.Valor.Id });
        }

        // Se recarga el evento para mostrar el cupo que queda realmente.
        await CargarEventoAsync(id, ct);
        ViewData["Error"] = venta.Codigo is null ? venta.Error : $"No se registró la venta. {venta.Error}";
        return Page();
    }

    private async Task CargarEventoAsync(int id, CancellationToken ct)
    {
        var evento = await api.EventoAsync(id, ct);
        Evento = evento.Valor;
        ViewData["Error"] = evento.Error;
    }
}
