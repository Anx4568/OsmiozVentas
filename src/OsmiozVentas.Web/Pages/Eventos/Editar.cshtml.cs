using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OsmiozVentas.Web.Api;

namespace OsmiozVentas.Web.Pages.Eventos;

public class EditarModel(ApiClient api) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }

    [BindProperty, Required(ErrorMessage = "Escribe el nombre del evento.")]
    [StringLength(150, ErrorMessage = "El nombre admite hasta 150 caracteres.")]
    public string Nombre { get; set; } = "";

    [BindProperty, Display(Name = "Fecha y hora (Lima)"), Required(ErrorMessage = "Indica la fecha y la hora.")]
    public DateTime? Fecha { get; set; }

    [BindProperty, Display(Name = "Precio de la entrada (S/)"), Required(ErrorMessage = "Indica el precio.")]
    public decimal? Precio { get; set; }

    [BindProperty, Display(Name = "Capacidad total"), Required(ErrorMessage = "Indica la capacidad.")]
    public int? Capacidad { get; set; }

    public bool EsNuevo => Id is null;
    public EventoDto? Evento { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        await CargarEventoAsync(ct);
        if (Evento is null)
            return;

        Nombre = Evento.Nombre;
        Fecha = Formato.EnLima(Evento.FechaEvento);
        Precio = Evento.PrecioEntrada;
        Capacidad = Evento.CapacidadTotal;
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            // Los límites de precio, capacidad y fecha los decide la API; aquí se muestra su respuesta.
            var datos = new GuardarEventoRequest(Nombre, Formato.DesdeLima(Fecha!.Value), Precio!.Value, Capacidad!.Value);
            var guardado = await api.GuardarEventoAsync(Id, datos, ct);
            if (guardado.Ok)
            {
                TempData["Exito"] = EsNuevo ? $"Evento creado: {guardado.Valor!.Nombre}." : $"Cambios guardados en {guardado.Valor!.Nombre}.";
                return RedirectToPage("/Index");
            }

            await CargarEventoAsync(ct);
            ViewData["Error"] = guardado.Error;
            return Page();
        }

        await CargarEventoAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostEstadoAsync(int id, bool activo, CancellationToken ct)
    {
        var cambio = await api.CambiarEstadoEventoAsync(id, activo, ct);
        if (cambio.Ok)
            TempData["Exito"] = activo ? "Evento activado." : "Evento desactivado: ya no se puede vender.";
        else
            TempData["Error"] = cambio.Error;
        return RedirectToPage(new { id });
    }

    private async Task CargarEventoAsync(CancellationToken ct)
    {
        if (Id is null)
            return;
        var evento = await api.EventoAsync(Id.Value, ct);
        Evento = evento.Valor;
        ViewData["Error"] = evento.Error;
    }
}
