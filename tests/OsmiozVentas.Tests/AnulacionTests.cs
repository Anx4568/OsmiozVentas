using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using OsmiozVentas.Api.Dtos;

namespace OsmiozVentas.Tests;

public class AnulacionTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Anular_devuelve_el_cupo_y_conserva_la_venta_como_anulada()
    {
        var (eventoId, venta) = await VenderTodoAsync(capacidad: 5);
        var admin = await api.ClienteAsync("admin");
        var vendedor = await api.ClienteAsync("vendedor1");

        var respuesta = await admin.PostAsync($"/api/ventas/{venta.Id}/anulacion", null);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var anulada = await respuesta.Content.ReadFromJsonAsync<VentaDto>();
        Assert.Equal("Anulada", anulada!.Estado);
        Assert.NotNull(anulada.FechaAnulacion);

        var evento = await vendedor.GetFromJsonAsync<EventoDto>($"/api/eventos/{eventoId}");
        Assert.Equal(5, evento!.Disponibles);
        Assert.Equal(anulada, await vendedor.GetFromJsonAsync<VentaDto>($"/api/ventas/{venta.Id}"));

        var nuevaVenta = await vendedor.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(eventoId, 5));
        Assert.Equal(HttpStatusCode.Created, nuevaVenta.StatusCode);
    }

    [Fact]
    public async Task Una_venta_solo_se_anula_una_vez()
    {
        var (eventoId, venta) = await VenderTodoAsync(capacidad: 3);
        var admin = await api.ClienteAsync("admin");
        await admin.PostAsync($"/api/ventas/{venta.Id}/anulacion", null);

        var segunda = await admin.PostAsync($"/api/ventas/{venta.Id}/anulacion", null);

        Assert.Equal(HttpStatusCode.Conflict, segunda.StatusCode);
        Assert.Equal("La venta ya estaba anulada.", (await segunda.Content.ReadFromJsonAsync<ProblemDetails>())!.Title);
        var evento = await admin.GetFromJsonAsync<EventoDto>($"/api/eventos/{eventoId}");
        Assert.Equal(3, evento!.Disponibles);
    }

    [Fact]
    public async Task El_vendedor_no_puede_anular_ni_sus_propias_ventas()
    {
        var (_, venta) = await VenderTodoAsync(capacidad: 1);
        var vendedor = await api.ClienteAsync("vendedor1");

        var respuesta = await vendedor.PostAsync($"/api/ventas/{venta.Id}/anulacion", null);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("Registrada", (await vendedor.GetFromJsonAsync<VentaDto>($"/api/ventas/{venta.Id}"))!.Estado);
    }

    [Fact]
    public async Task Anular_una_venta_inexistente_devuelve_404()
    {
        var admin = await api.ClienteAsync("admin");
        var respuesta = await admin.PostAsync("/api/ventas/9999/anulacion", null);
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    private async Task<(int EventoId, VentaDto Venta)> VenderTodoAsync(int capacidad)
    {
        var eventoId = await api.CrearEventoAsync(capacidad);
        var vendedor = await api.ClienteAsync("vendedor1");
        var respuesta = await vendedor.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(eventoId, capacidad));
        respuesta.EnsureSuccessStatusCode();
        return (eventoId, (await respuesta.Content.ReadFromJsonAsync<VentaDto>())!);
    }
}
