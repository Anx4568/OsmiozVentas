using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using OsmiozVentas.Api.Dtos;

namespace OsmiozVentas.Tests;

public class ErroresYSwaggerTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Un_fallo_inesperado_devuelve_500_sin_revelar_detalles()
    {
        await using var sinBase = api.WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:OsmiozVentas",
            api.CadenaConexion.Replace("OsmiozVentas_Test_", "NoExiste_") + ";Connect Timeout=2"));

        var respuesta = await sinBase.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest("admin", "x"));

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType!.MediaType);
        var cuerpo = await respuesta.Content.ReadAsStringAsync();
        Assert.Contains("traceId", cuerpo);
        Assert.DoesNotContain("SqlException", cuerpo);
        Assert.DoesNotContain("NoExiste_", cuerpo);
    }

    [Fact]
    public async Task Los_rechazos_por_token_y_por_rol_explican_el_motivo()
    {
        var sinToken = await api.CreateClient().GetAsync("/api/ventas");
        var admin = await api.ClienteAsync("admin");
        var sinRol = await admin.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(1, 1));

        Assert.Equal(HttpStatusCode.Unauthorized, sinToken.StatusCode);
        Assert.Equal("Necesitas un token válido para continuar.", await TituloAsync(sinToken));
        Assert.Equal(HttpStatusCode.Forbidden, sinRol.StatusCode);
        Assert.Equal("Tu rol no permite esta operación.", await TituloAsync(sinRol));
    }

    [Fact]
    public async Task Swagger_documenta_los_endpoints_y_permite_enviar_el_token()
    {
        var json = await api.CreateClient().GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");

        var rutas = json.GetProperty("paths").EnumerateObject().Select(r => r.Name);
        Assert.Contains("/api/auth/login", rutas);
        Assert.Contains("/api/ventas/{id}/anulacion", rutas);
        Assert.Equal("bearer", json.GetProperty("components").GetProperty("securitySchemes")
            .GetProperty("Bearer").GetProperty("scheme").GetString());
        Assert.Equal(HttpStatusCode.OK, (await api.CreateClient().GetAsync("/swagger/index.html")).StatusCode);
    }

    private static async Task<string?> TituloAsync(HttpResponseMessage respuesta) =>
        (await respuesta.Content.ReadFromJsonAsync<ProblemDetails>())!.Title;
}
