using System.Net;
using System.Net.Http.Json;
using Microsoft.Data.SqlClient;
using OsmiozVentas.Api.Dtos;

namespace OsmiozVentas.Tests;

/// <summary>Trabaja sobre 12 eventos propios fechados en 2090, lejos de los de prueba.</summary>
public class FiltroEventosTests(ApiFixture api) : IClassFixture<ApiFixture>, IAsyncLifetime
{
    private const string Rango = "desde=2090-01-01T00:00:00Z&hasta=2091-01-01T00:00:00Z";

    public async Task InitializeAsync()
    {
        await using var conexion = new SqlConnection(api.CadenaConexion);
        await conexion.OpenAsync();
        await using var comando = new SqlCommand(
            """
            IF NOT EXISTS (SELECT 1 FROM dbo.Eventos WHERE FechaEvento >= '2090')
            INSERT INTO dbo.Eventos (Nombre, FechaEvento, PrecioEntrada, CapacidadTotal)
            SELECT CONCAT(N'Música 100% en vivo ', n), DATEADD(DAY, n - 1, '2090-01-01'), 10, 10
            FROM (VALUES (1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12)) AS t (n)
            """, conexion);
        await comando.ExecuteNonQueryAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Pagina_los_resultados_sin_repetir_ni_perder_eventos()
    {
        var paginas = new List<PaginaDto<EventoDto>>();
        for (var n = 1; n <= 4; n++)
            paginas.Add(await BuscarAsync($"{Rango}&tamano=5&pagina={n}"));

        Assert.Equal([5, 5, 2, 0], paginas.Select(p => p.Items.Count));
        Assert.All(paginas, p => Assert.Equal(12, p.Total));
        Assert.Equal(12, paginas.SelectMany(p => p.Items).Select(e => e.Id).Distinct().Count());
    }

    [Theory]
    [InlineData("musica", 12)]          // sin tilde ni mayúsculas
    [InlineData("vivo 12", 1)]
    [InlineData("100%25 en", 12)]       // % es texto, no comodín
    [InlineData("1%25vivo", 0)]
    [InlineData("no existe", 0)]
    public async Task Filtra_por_parte_del_nombre(string nombre, int esperados)
    {
        Assert.Equal(esperados, (await BuscarAsync($"{Rango}&nombre={nombre}")).Total);
    }

    [Fact]
    public async Task El_rango_incluye_desde_y_excluye_hasta()
    {
        var pagina = await BuscarAsync("desde=2090-01-03T00:00:00Z&hasta=2090-01-05T00:00:00Z");
        Assert.Equal([3, 4], pagina.Items.Select(e => e.FechaEvento.Day));
    }

    [Theory]
    [InlineData("desde=2090-02-01&hasta=2090-01-01")]
    [InlineData("pagina=0")]
    [InlineData("tamano=0")]
    [InlineData("tamano=51")]
    [InlineData("pagina=2147483647")]
    [InlineData("desde=ayer")]
    public async Task Un_filtro_invalido_devuelve_400(string consulta)
    {
        var cliente = await api.ClienteAsync("vendedor1");
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.GetAsync($"/api/eventos?{consulta}")).StatusCode);
    }

    private async Task<PaginaDto<EventoDto>> BuscarAsync(string consulta)
    {
        var cliente = await api.ClienteAsync("vendedor1");
        return (await cliente.GetFromJsonAsync<PaginaDto<EventoDto>>($"/api/eventos?{consulta}"))!;
    }
}
