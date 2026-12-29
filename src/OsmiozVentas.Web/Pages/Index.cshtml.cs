using Microsoft.AspNetCore.Mvc.RazorPages;
using OsmiozVentas.Web.Api;

namespace OsmiozVentas.Web.Pages;

public class IndexModel(ApiClient api) : PageModel
{
    public List<EventoDto>? Eventos { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        var eventos = await api.EventosAsync(ct);
        Eventos = eventos.Valor;
        ViewData["Error"] = eventos.Error;
    }
}
