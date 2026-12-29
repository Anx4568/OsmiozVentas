using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OsmiozVentas.Web.Api;

namespace OsmiozVentas.Web.Pages;

public class LoginModel(ApiClient api) : PageModel
{
    [BindProperty, Display(Name = "Usuario"), Required(ErrorMessage = "Escribe tu usuario.")]
    public string NombreUsuario { get; set; } = "";

    [BindProperty, Display(Name = "Contraseña"), DataType(DataType.Password), Required(ErrorMessage = "Escribe tu contraseña.")]
    public string Password { get; set; } = "";

    public IActionResult OnGet(bool caducada = false)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToPage("/Index");
        if (caducada)
            ViewData["Error"] = "Tu sesión caducó. Inicia sesión de nuevo.";
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? volver, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Page();

        var login = await api.LoginAsync(NombreUsuario, Password, ct);
        if (!login.Ok)
        {
            ViewData["Error"] = login.Error;
            return Page();
        }

        await Sesion.IniciarAsync(HttpContext, login.Valor!);
        return Url.IsLocalUrl(volver) ? LocalRedirect(volver) : RedirectToPage("/Index");
    }

    public async Task<IActionResult> OnPostSalirAsync()
    {
        await HttpContext.SignOutAsync();
        return RedirectToPage("/Login");
    }
}
