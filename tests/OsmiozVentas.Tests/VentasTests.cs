using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using OsmiozVentas.Api.Dtos;

namespace OsmiozVentas.Tests;

public class VentasTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task El_servidor_calcula_total_y_vendedor_e_ignora_los_del_cliente()
    {
        var eventoId = await api.CrearEventoAsync(capacidad: 5, precio: 80m);
        var cliente = await api.ClienteAsync("vendedor1");

        var respuesta = await cliente.PostAsJsonAsync("/api/ventas",
            new { eventoId, cantidad = 2, importeTotal = 1, total = 1, vendedorId = 3 });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var venta = await respuesta.Content.ReadFromJsonAsync<VentaDto>();
        Assert.Equal(160m, venta!.ImporteTotal);
        Assert.Equal("Víctor Vendedor", venta.Vendedor);
        Assert.Equal("Registrada", venta.Estado);

        var guardada = await cliente.GetFromJsonAsync<VentaDto>(respuesta.Headers.Location);
        Assert.Equal(venta, guardada);

        var evento = await cliente.GetFromJsonAsync<EventoDto>($"/api/eventos/{eventoId}");
        Assert.Equal(2, evento!.Vendidas);
        Assert.Equal(3, evento.Disponibles);
    }

    [Theory]
    [InlineData(5, true, 30, 6, "Solo quedan 5 entradas disponibles.")]
    [InlineData(5, false, 30, 1, "El evento está inactivo.")]
    [InlineData(5, true, -1, 1, "El evento ya se realizó.")]
    [InlineData(5, true, 30, int.MaxValue, "Solo quedan 5 entradas disponibles.")]
    public async Task Una_venta_no_permitida_devuelve_409_con_el_motivo(
        int capacidad, bool activo, int dias, int cantidad, string motivo)
    {
        var eventoId = await api.CrearEventoAsync(capacidad, activo: activo, dias: dias);
        var cliente = await api.ClienteAsync("vendedor1");

        var respuesta = await cliente.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(eventoId, cantidad));

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal(motivo, (await respuesta.Content.ReadFromJsonAsync<ProblemDetails>())!.Title);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Una_cantidad_invalida_devuelve_400(int cantidad)
    {
        var cliente = await api.ClienteAsync("vendedor1");
        var respuesta = await cliente.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(1, cantidad));
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Un_evento_inexistente_devuelve_404()
    {
        var cliente = await api.ClienteAsync("vendedor1");
        var respuesta = await cliente.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(9999, 1));
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task El_admin_no_puede_vender()
    {
        var cliente = await api.ClienteAsync("admin");
        var respuesta = await cliente.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(1, 1));
        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task El_vendedor_solo_ve_sus_ventas_y_el_admin_las_ve_todas()
    {
        var eventoId = await api.CrearEventoAsync(capacidad: 5);
        var vendedor1 = await api.ClienteAsync("vendedor1");
        var vendedor2 = await api.ClienteAsync("vendedor2");
        var admin = await api.ClienteAsync("admin");
        var respuesta = await vendedor1.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(eventoId, 1));
        var venta = await respuesta.Content.ReadFromJsonAsync<VentaDto>();

        Assert.Contains(venta!, (await vendedor1.GetFromJsonAsync<List<VentaDto>>("/api/ventas"))!);
        Assert.DoesNotContain(venta!, (await vendedor2.GetFromJsonAsync<List<VentaDto>>("/api/ventas"))!);
        Assert.Contains(venta!, (await admin.GetFromJsonAsync<List<VentaDto>>("/api/ventas"))!);

        Assert.Equal(HttpStatusCode.NotFound, (await vendedor2.GetAsync($"/api/ventas/{venta!.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/ventas/{venta.Id}")).StatusCode);
    }
}
