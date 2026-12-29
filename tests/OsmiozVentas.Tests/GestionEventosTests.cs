using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using OsmiozVentas.Api.Dtos;

namespace OsmiozVentas.Tests;

public class GestionEventosTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static GuardarEventoRequest Datos(string nombre = "Feria del Libro", decimal precio = 25.5m, int capacidad = 100, int dias = 15) =>
        new(nombre, DateTimeOffset.UtcNow.AddDays(dias), precio, capacidad);

    [Fact]
    public async Task El_admin_crea_un_evento_activo_y_listo_para_vender()
    {
        var admin = await api.ClienteAsync("admin");

        var respuesta = await admin.PostAsJsonAsync("/api/eventos", Datos());

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var evento = await admin.GetFromJsonAsync<EventoDto>(respuesta.Headers.Location);
        Assert.Equal("Feria del Libro", evento!.Nombre);
        Assert.Equal(25.5m, evento.PrecioEntrada);
        Assert.Equal(100, evento.Disponibles);
        Assert.True(evento.Activo);
    }

    public static TheoryData<GuardarEventoRequest> DatosInvalidos => new()
    {
        Datos(nombre: "   "),
        Datos(nombre: new string('x', 151)),
        Datos(precio: -1),
        Datos(precio: 10.555m),
        Datos(capacidad: 0),
        Datos(capacidad: 1_000_001),
        Datos(dias: -1)
    };

    [Theory]
    [MemberData(nameof(DatosInvalidos))]
    public async Task Los_datos_invalidos_devuelven_400(GuardarEventoRequest datos)
    {
        var admin = await api.ClienteAsync("admin");
        var respuesta = await admin.PostAsJsonAsync("/api/eventos", datos);
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Editar_cambia_el_evento_pero_no_el_importe_de_ventas_anteriores()
    {
        var id = await api.CrearEventoAsync(capacidad: 5, precio: 50m);
        var admin = await api.ClienteAsync("admin");
        var vendedor = await api.ClienteAsync("vendedor1");
        var creada = await vendedor.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(id, 2));
        var venta = await creada.Content.ReadFromJsonAsync<VentaDto>();

        var respuesta = await admin.PutAsJsonAsync($"/api/eventos/{id}", Datos(precio: 70m, capacidad: 8));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var evento = await respuesta.Content.ReadFromJsonAsync<EventoDto>();
        Assert.Equal(70m, evento!.PrecioEntrada);
        Assert.Equal(6, evento.Disponibles);
        Assert.Equal(100m, (await vendedor.GetFromJsonAsync<VentaDto>($"/api/ventas/{venta!.Id}"))!.ImporteTotal);
    }

    [Fact]
    public async Task La_capacidad_no_puede_quedar_por_debajo_de_lo_vendido()
    {
        var id = await api.CrearEventoAsync(capacidad: 5);
        var admin = await api.ClienteAsync("admin");
        var vendedor = await api.ClienteAsync("vendedor1");
        await vendedor.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(id, 3));

        var menor = await admin.PutAsJsonAsync($"/api/eventos/{id}", Datos(capacidad: 2));
        var justa = await admin.PutAsJsonAsync($"/api/eventos/{id}", Datos(capacidad: 3));

        Assert.Equal(HttpStatusCode.Conflict, menor.StatusCode);
        Assert.Equal("La capacidad no puede ser menor que las entradas ya vendidas (3).",
            (await menor.Content.ReadFromJsonAsync<ProblemDetails>())!.Title);
        Assert.Equal(HttpStatusCode.OK, justa.StatusCode);
    }

    [Fact]
    public async Task Reducir_la_capacidad_mientras_se_vende_no_provoca_sobreventa()
    {
        var id = await api.CrearEventoAsync(capacidad: 10);
        var admin = await api.ClienteAsync("admin");
        var vendedor = await api.ClienteAsync("vendedor1");

        var ventas = Enumerable.Range(0, 10).Select(_ => vendedor.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(id, 1)));
        var ediciones = Enumerable.Range(3, 5).Select(c => admin.PutAsJsonAsync($"/api/eventos/{id}", Datos(capacidad: c)));
        var respuestas = await Task.WhenAll(ventas.Concat(ediciones));

        Assert.All(respuestas, r => Assert.True(r.IsSuccessStatusCode || r.StatusCode == HttpStatusCode.Conflict));
        var evento = await admin.GetFromJsonAsync<EventoDto>($"/api/eventos/{id}");
        Assert.True(evento!.Disponibles >= 0, $"Vendidas {evento.Vendidas} de {evento.CapacidadTotal}");
    }

    [Fact]
    public async Task Un_evento_desactivado_no_se_vende_y_se_puede_reactivar()
    {
        var id = await api.CrearEventoAsync(capacidad: 5);
        var admin = await api.ClienteAsync("admin");
        var vendedor = await api.ClienteAsync("vendedor1");

        var desactivar = await admin.PatchAsJsonAsync($"/api/eventos/{id}/estado", new CambiarEstadoRequest(false));
        var ventaInactivo = await vendedor.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(id, 1));
        await admin.PatchAsJsonAsync($"/api/eventos/{id}/estado", new CambiarEstadoRequest(true));
        var ventaActivo = await vendedor.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(id, 1));

        Assert.Equal(HttpStatusCode.NoContent, desactivar.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, ventaInactivo.StatusCode);
        Assert.Equal(HttpStatusCode.Created, ventaActivo.StatusCode);
    }

    [Fact]
    public async Task Un_evento_pasado_se_puede_corregir_sin_cambiar_su_fecha()
    {
        var id = await api.CrearEventoAsync(capacidad: 5, dias: -10);
        var admin = await api.ClienteAsync("admin");
        var evento = await admin.GetFromJsonAsync<EventoDto>($"/api/eventos/{id}");

        var mismaFecha = await admin.PutAsJsonAsync($"/api/eventos/{id}",
            new GuardarEventoRequest("Nombre corregido", evento!.FechaEvento, 50m, 5));
        var otraFechaPasada = await admin.PutAsJsonAsync($"/api/eventos/{id}", Datos(dias: -5));

        Assert.Equal(HttpStatusCode.OK, mismaFecha.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, otraFechaPasada.StatusCode);
    }

    [Fact]
    public async Task Un_evento_inexistente_devuelve_404()
    {
        var admin = await api.ClienteAsync("admin");
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync("/api/eventos/9999", Datos())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await admin.PatchAsJsonAsync("/api/eventos/9999/estado", new CambiarEstadoRequest(true))).StatusCode);
    }

    [Fact]
    public async Task El_vendedor_no_puede_administrar_eventos()
    {
        var vendedor = await api.ClienteAsync("vendedor1");
        Assert.Equal(HttpStatusCode.Forbidden, (await vendedor.PostAsJsonAsync("/api/eventos", Datos())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await vendedor.PutAsJsonAsync("/api/eventos/1", Datos())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await vendedor.PatchAsJsonAsync("/api/eventos/1/estado", new CambiarEstadoRequest(false))).StatusCode);
    }
}
