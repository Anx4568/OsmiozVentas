using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using OsmiozVentas.Web.Api;
using OsmiozVentas.Web.Pages;

namespace OsmiozVentas.Tests;

/// <summary>La web ante lo que puede responder la API, simulada aquí con respuestas fijas.</summary>
public sealed class WebTests : IDisposable
{
    private static readonly EventoDto Evento =
        new(1, "Concierto de Verano", DateTime.UtcNow.AddDays(30), 80m, 5, 3, 2, true);

    private readonly ApiFalsa _api = new();
    private readonly WebApplicationFactory<LoginModel> _web;
    private readonly HttpClient _navegador;

    public WebTests()
    {
        _web = new WebApplicationFactory<LoginModel>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(s => s.AddHttpClient<ApiClient>().ConfigurePrimaryHttpMessageHandler(() => _api)));
        _navegador = _web.CreateClient();
    }

    [Fact]
    public async Task Sin_sesion_se_pide_iniciar_sesion()
    {
        var respuesta = await _navegador.GetAsync("/");
        Assert.Equal("/Login", respuesta.RequestMessage!.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task Si_la_venta_falla_el_vendedor_ve_el_motivo_y_el_cupo_actual()
    {
        await IniciarSesionAsync(Roles.Vendedor);
        _api.Responder = p => p.Method == HttpMethod.Post
            ? Json(HttpStatusCode.Conflict, new { title = "Solo quedan 2 entradas disponibles." })
            : Json(HttpStatusCode.OK, Evento);

        var html = await EnviarAsync("/Vender/1", new() { ["Cantidad"] = "4" });

        Assert.Contains("No se registró la venta. Solo quedan 2 entradas disponibles.", html);
        Assert.Contains("2 de 5", html);
    }

    [Fact]
    public async Task Si_la_venta_sale_bien_el_vendedor_ve_el_ticket()
    {
        await IniciarSesionAsync(Roles.Vendedor);
        var venta = new VentaDto(42, 1, Evento.Nombre, Evento.FechaEvento, "Víctor", 2, 160m, DateTime.UtcNow, "Registrada", null);
        _api.Responder = p => p.RequestUri!.AbsolutePath.StartsWith("/api/ventas")
            ? Json(HttpStatusCode.OK, venta)
            : Json(HttpStatusCode.OK, Evento);

        var html = await EnviarAsync("/Vender/1", new() { ["Cantidad"] = "2" });

        Assert.Contains("Venta registrada: 2 entradas por S/ 160.00.", html);
        Assert.Contains("N.º 00042", html);
    }

    [Fact]
    public async Task Si_el_token_caduca_vuelve_al_login_con_una_explicacion()
    {
        await IniciarSesionAsync(Roles.Vendedor);
        _api.Responder = _ => new HttpResponseMessage(HttpStatusCode.Unauthorized);

        var respuesta = await _navegador.GetAsync("/");

        Assert.Equal("/Login", respuesta.RequestMessage!.RequestUri!.AbsolutePath);
        Assert.Contains("Tu sesión caducó.", await LeerAsync(respuesta));
    }

    [Fact]
    public async Task Si_la_api_no_responde_se_muestra_un_aviso()
    {
        await IniciarSesionAsync(Roles.Vendedor);
        _api.Responder = _ => throw new HttpRequestException("apagada");

        var respuesta = await _navegador.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("No pudimos conectar con el servidor.", await LeerAsync(respuesta));
    }

    [Fact]
    public async Task Al_crear_un_evento_la_hora_de_Lima_se_envia_en_UTC_y_el_precio_con_decimales()
    {
        await IniciarSesionAsync(Roles.Admin);
        string? enviado = null;
        _api.Responder = p =>
        {
            if (p.Method == HttpMethod.Get)
                return Json(HttpStatusCode.OK, new PaginaDto<EventoDto>([Evento], 1, 10, 1));
            enviado = new StreamReader(p.Content!.ReadAsStream()).ReadToEnd();
            return Json(HttpStatusCode.Created, Evento);
        };

        var html = await EnviarAsync("/Eventos/Editar", new()
        {
            ["Nombre"] = "Feria", ["Fecha"] = "2030-01-15T20:00", ["Precio"] = "80.50", ["Capacidad"] = "10"
        });

        Assert.Contains("Evento creado", html);
        Assert.Contains("2030-01-16T01:00:00Z", enviado);
        Assert.Contains("80.50", enviado);
    }

    [Fact]
    public async Task Los_dias_elegidos_se_consultan_completos_en_hora_de_Lima()
    {
        await IniciarSesionAsync(Roles.Vendedor);
        string? consulta = null;
        _api.Responder = p =>
        {
            consulta = Uri.UnescapeDataString(p.RequestUri!.Query);
            return Json(HttpStatusCode.OK, new PaginaDto<EventoDto>([Evento], 1, 10, 25));
        };

        var html = await LeerAsync(await _navegador.GetAsync("/?Nombre=m%C3%BAsica&Desde=2030-01-15&Hasta=2030-01-15"));

        Assert.Contains("nombre=música", consulta);
        Assert.Contains("desde=2030-01-15T05:00:00Z", consulta);
        Assert.Contains("hasta=2030-01-16T05:00:00Z", consulta);
        Assert.Contains("Página 1 de 3", html);
        Assert.Contains("Desde=2030-01-15&Hasta=2030-01-15&pagina=2", html);
    }

    [Fact]
    public async Task El_resumen_de_ventas_no_cuenta_las_anuladas()
    {
        await IniciarSesionAsync(Roles.Vendedor);
        var venta = new VentaDto(1, 1, Evento.Nombre, Evento.FechaEvento, "Víctor", 3, 240m, DateTime.UtcNow, "Registrada", null);
        _api.Responder = _ => Json(HttpStatusCode.OK, new[]
        {
            venta,
            venta with { Id = 2, Cantidad = 1, ImporteTotal = 80m },
            venta with { Id = 3, Cantidad = 5, ImporteTotal = 400m, Estado = "Anulada", FechaAnulacion = DateTime.UtcNow }
        });

        var html = await LeerAsync(await _navegador.GetAsync("/Ventas"));

        Assert.Contains("<dt>Ventas registradas</dt><dd>2</dd>", html);
        Assert.Contains("<dt>Entradas vendidas</dt><dd>4</dd>", html);
        Assert.Contains("<dt>Importe total</dt><dd>S/ 320.00</dd>", html);
        Assert.Contains("N.º 00003", html);
    }

    [Fact]
    public async Task El_admin_no_llega_al_formulario_de_venta()
    {
        await IniciarSesionAsync(Roles.Admin);
        _api.Responder = _ => Json(HttpStatusCode.OK, new PaginaDto<EventoDto>([Evento], 1, 10, 1));

        var respuesta = await _navegador.GetAsync("/Vender/1");

        Assert.Equal("/", respuesta.RequestMessage!.RequestUri!.AbsolutePath);
    }

    private async Task IniciarSesionAsync(string rol)
    {
        _api.Responder = p => p.Method == HttpMethod.Post
            ? Json(HttpStatusCode.OK, new LoginResponse("token", DateTime.UtcNow.AddHours(1), "Víctor", rol))
            : Json(HttpStatusCode.OK, new PaginaDto<EventoDto>([Evento], 1, 10, 1));
        await EnviarAsync("/Login", new() { ["NombreUsuario"] = "usuario", ["Password"] = "clave" });
    }

    /// <summary>Abre la página, toma el token antifalsificación del formulario y lo envía.</summary>
    private async Task<string> EnviarAsync(string ruta, Dictionary<string, string> campos)
    {
        var pagina = await _navegador.GetStringAsync(ruta);
        campos["__RequestVerificationToken"] =
            Regex.Match(pagina, "__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)").Groups[1].Value;
        return await LeerAsync(await _navegador.PostAsync(ruta, new FormUrlEncodedContent(campos)));
    }

    private static async Task<string> LeerAsync(HttpResponseMessage respuesta) =>
        WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());

    private static HttpResponseMessage Json(HttpStatusCode codigo, object cuerpo) =>
        new(codigo) { Content = JsonContent.Create(cuerpo) };

    public void Dispose() => _web.Dispose();

    private sealed class ApiFalsa : HttpMessageHandler
    {
        public Func<HttpRequestMessage, HttpResponseMessage> Responder { get; set; } = _ => new(HttpStatusCode.NotFound);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(Responder(request));
    }
}
