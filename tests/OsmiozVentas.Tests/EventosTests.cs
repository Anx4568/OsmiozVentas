using System.Net;
using System.Net.Http.Json;
using OsmiozVentas.Api.Dtos;

namespace OsmiozVentas.Tests;

public class EventosTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Sin_token_devuelve_401()
    {
        var respuesta = await api.CreateClient().GetAsync("/api/eventos");
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("vendedor1")]
    public async Task Ambos_roles_ven_los_tres_eventos_de_prueba(string usuario)
    {
        var cliente = await api.ClienteAsync(usuario);
        var eventos = (await cliente.GetFromJsonAsync<PaginaDto<EventoDto>>("/api/eventos"))!.Items;

        Assert.Equal(3, eventos.Count);
        Assert.Contains(eventos, e => e is { Activo: true, CapacidadTotal: 5 } && e.FechaEvento > DateTime.UtcNow);
        Assert.Contains(eventos, e => !e.Activo);
        Assert.Contains(eventos, e => e.FechaEvento < DateTime.UtcNow);
        Assert.All(eventos, e => Assert.Equal(e.CapacidadTotal - e.Vendidas, e.Disponibles));
        Assert.All(eventos, e => Assert.Equal(DateTimeKind.Utc, e.FechaEvento.Kind));
    }

    [Fact]
    public async Task El_detalle_devuelve_el_evento_o_404()
    {
        var cliente = await api.ClienteAsync("vendedor1");
        var evento = await cliente.GetFromJsonAsync<EventoDto>("/api/eventos/1");
        var noExiste = await cliente.GetAsync("/api/eventos/9999");

        Assert.Equal("Concierto de Verano", evento!.Nombre);
        Assert.Equal(80m, evento.PrecioEntrada);
        Assert.Equal(HttpStatusCode.NotFound, noExiste.StatusCode);
    }
}
