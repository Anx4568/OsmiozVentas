using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using OsmiozVentas.Api.Dtos;

namespace OsmiozVentas.Tests;

public class LoginTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Theory]
    [InlineData("admin", "Admin123!", "Admin")]
    [InlineData("vendedor1", "Vendedor123!", "Vendedor")]
    public async Task Credenciales_validas_devuelven_token_con_usuario_y_rol(string usuario, string password, string rol)
    {
        var respuesta = await api.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(usuario, password));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var login = await respuesta.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.Equal(rol, login!.Rol);
        Assert.True(login.ExpiraEn > DateTime.UtcNow);

        var token = new JwtSecurityTokenHandler().ReadJwtToken(login.Token);
        Assert.Equal(rol, token.Claims.Single(c => c.Type == "role").Value);
        Assert.True(int.Parse(token.Subject) > 0);
    }

    [Fact]
    public async Task Clave_erronea_y_usuario_inexistente_reciben_el_mismo_401()
    {
        var cliente = api.CreateClient();
        var claveErronea = await cliente.PostAsJsonAsync("/api/auth/login", new LoginRequest("admin", "incorrecta"));
        var noExiste = await cliente.PostAsJsonAsync("/api/auth/login", new LoginRequest("nadie", "incorrecta"));

        Assert.Equal(HttpStatusCode.Unauthorized, claveErronea.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, noExiste.StatusCode);
        var a = await claveErronea.Content.ReadFromJsonAsync<ProblemDetails>();
        var b = await noExiste.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(a!.Title, b!.Title);
    }

    [Fact]
    public async Task Datos_vacios_devuelven_400()
    {
        var respuesta = await api.CreateClient().PostAsJsonAsync("/api/auth/login", new { });
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }
}
