using System.Net;
using System.Net.Http.Json;
using OsmiozVentas.Api.Dtos;

namespace OsmiozVentas.Tests;

/// <summary>El caso central del reto: varios puntos de venta operando a la vez sobre el mismo evento.</summary>
public class ConcurrenciaTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Veinte_ventas_simultaneas_nunca_superan_un_cupo_de_cinco()
    {
        var eventoId = await api.CrearEventoAsync(capacidad: 5);
        var vendedor1 = await api.ClienteAsync("vendedor1");
        var vendedor2 = await api.ClienteAsync("vendedor2");

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
            (i % 2 == 0 ? vendedor1 : vendedor2)
                .PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(eventoId, 1))));

        Assert.Equal(5, respuestas.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(15, respuestas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        var evento = await vendedor1.GetFromJsonAsync<EventoDto>($"/api/eventos/{eventoId}");
        Assert.Equal(5, evento!.Vendidas);
        Assert.Equal(0, evento.Disponibles);
    }

    [Fact]
    public async Task Diez_anulaciones_simultaneas_de_una_venta_solo_devuelven_el_cupo_una_vez()
    {
        var eventoId = await api.CrearEventoAsync(capacidad: 5);
        var vendedor = await api.ClienteAsync("vendedor1");
        var admin = await api.ClienteAsync("admin");
        var creada = await vendedor.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(eventoId, 2));
        var venta = await creada.Content.ReadFromJsonAsync<VentaDto>();

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            admin.PostAsync($"/api/ventas/{venta!.Id}/anulacion", null)));

        Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(9, respuestas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        var evento = await admin.GetFromJsonAsync<EventoDto>($"/api/eventos/{eventoId}");
        Assert.Equal(5, evento!.Disponibles);
    }
}
