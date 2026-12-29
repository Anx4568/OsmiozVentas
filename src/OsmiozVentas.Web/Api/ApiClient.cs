using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace OsmiozVentas.Web.Api;

/// <summary>Resultado de una llamada: trae el valor o un mensaje listo para mostrar.</summary>
public record Resultado<T>(T? Valor, string? Error, HttpStatusCode? Codigo = null)
{
    public bool Ok => Error is null;
}

/// <summary>La API ya no acepta el token guardado; hay que volver a iniciar sesión.</summary>
public class SesionCaducadaException : Exception;

public class ApiClient(HttpClient http, ILogger<ApiClient> logger)
{
    private const string SinConexion = "No pudimos conectar con el servidor. Vuelve a intentarlo en unos minutos.";

    public Task<Resultado<LoginResponse>> LoginAsync(string nombreUsuario, string password, CancellationToken ct) =>
        EnviarAsync<LoginResponse>(HttpMethod.Post, "api/auth/login", ct, new { nombreUsuario, password }, esLogin: true);

    /// <param name="desde">UTC, incluido.</param>
    /// <param name="hasta">UTC, excluido.</param>
    public Task<Resultado<PaginaDto<EventoDto>>> EventosAsync(
        string? nombre, DateTime? desde, DateTime? hasta, int pagina, CancellationToken ct)
    {
        var consulta = new Dictionary<string, string?>
        {
            ["nombre"] = nombre,
            ["desde"] = desde?.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
            ["hasta"] = hasta?.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
            ["pagina"] = pagina.ToString()
        };
        var ruta = QueryHelpers.AddQueryString("api/eventos", consulta.Where(c => !string.IsNullOrEmpty(c.Value)));
        return EnviarAsync<PaginaDto<EventoDto>>(HttpMethod.Get, ruta, ct);
    }

    public Task<Resultado<EventoDto>> EventoAsync(int id, CancellationToken ct) =>
        EnviarAsync<EventoDto>(HttpMethod.Get, $"api/eventos/{id}", ct);

    /// <param name="id">null crea un evento nuevo.</param>
    public Task<Resultado<EventoDto>> GuardarEventoAsync(int? id, GuardarEventoRequest evento, CancellationToken ct) =>
        id is null
            ? EnviarAsync<EventoDto>(HttpMethod.Post, "api/eventos", ct, evento)
            : EnviarAsync<EventoDto>(HttpMethod.Put, $"api/eventos/{id}", ct, evento);

    public Task<Resultado<object>> CambiarEstadoEventoAsync(int id, bool activo, CancellationToken ct) =>
        EnviarAsync<object>(HttpMethod.Patch, $"api/eventos/{id}/estado", ct, new { activo });

    public Task<Resultado<List<VentaDto>>> VentasAsync(CancellationToken ct) =>
        EnviarAsync<List<VentaDto>>(HttpMethod.Get, "api/ventas", ct);

    public Task<Resultado<VentaDto>> VentaAsync(int id, CancellationToken ct) =>
        EnviarAsync<VentaDto>(HttpMethod.Get, $"api/ventas/{id}", ct);

    // Si se corta la conexión al vender, la venta pudo haberse registrado: se avisa para no duplicarla.
    public Task<Resultado<VentaDto>> VenderAsync(int eventoId, int cantidad, CancellationToken ct) =>
        EnviarAsync<VentaDto>(HttpMethod.Post, "api/ventas", ct, new { eventoId, cantidad },
            sinConexion: "Se perdió la conexión con el servidor. Revisa «Mis ventas» antes de repetir la venta.");

    public Task<Resultado<VentaDto>> AnularAsync(int id, CancellationToken ct) =>
        EnviarAsync<VentaDto>(HttpMethod.Post, $"api/ventas/{id}/anulacion", ct);

    private async Task<Resultado<T>> EnviarAsync<T>(HttpMethod metodo, string ruta, CancellationToken ct,
        object? cuerpo = null, bool esLogin = false, string sinConexion = SinConexion)
    {
        using var peticion = new HttpRequestMessage(metodo, ruta);
        if (cuerpo is not null)
            peticion.Content = JsonContent.Create(cuerpo);

        try
        {
            using var respuesta = await http.SendAsync(peticion, ct);

            if (respuesta.StatusCode == HttpStatusCode.Unauthorized && !esLogin)
                throw new SesionCaducadaException();

            if (respuesta.StatusCode == HttpStatusCode.NoContent)
                return new Resultado<T>(default, null, respuesta.StatusCode);

            if (respuesta.IsSuccessStatusCode)
                return new Resultado<T>(await respuesta.Content.ReadFromJsonAsync<T>(ct), null, respuesta.StatusCode);

            return new Resultado<T>(default, await LeerErrorAsync(respuesta, ct), respuesta.StatusCode);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogError(ex, "La API no respondió a {Metodo} {Ruta}", metodo, ruta);
            return new Resultado<T>(default, sinConexion);
        }
    }

    /// <summary>La API responde los errores como ProblemDetails; los de validación traen además "errors".</summary>
    private static async Task<string> LeerErrorAsync(HttpResponseMessage respuesta, CancellationToken ct)
    {
        const string generico = "No pudimos completar la operación. Vuelve a intentarlo.";
        if (respuesta.StatusCode >= HttpStatusCode.InternalServerError)
            return generico;

        try
        {
            using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync(ct));
            if (json.RootElement.TryGetProperty("errors", out var errores))
                return string.Join(" ", errores.EnumerateObject().SelectMany(e => e.Value.EnumerateArray()).Select(m => m.GetString()));
            return json.RootElement.GetProperty("title").GetString() ?? generico;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException)
        {
            return respuesta.StatusCode == HttpStatusCode.Forbidden ? "Tu rol no permite esta operación." : generico;
        }
    }
}
