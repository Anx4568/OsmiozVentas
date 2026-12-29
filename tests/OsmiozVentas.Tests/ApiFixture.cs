using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using OsmiozVentas.Api.Controllers;
using OsmiozVentas.Api.Dtos;

namespace OsmiozVentas.Tests;

/// <summary>
/// Levanta la API contra una base SQL Server propia, creada con los scripts de /database
/// y eliminada al terminar. Cada clase de pruebas recibe la suya, así no se interfieren.
/// </summary>
public sealed class ApiFixture : WebApplicationFactory<AuthController>, IAsyncLifetime
{
    public const string ClaveJwt = "clave-solo-para-pruebas-automatizadas-0123456789";

    private static readonly string Servidor =
        Environment.GetEnvironmentVariable("OSMIOZ_TEST_SQL")
        ?? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true";

    private readonly string _baseDatos = $"OsmiozVentas_Test_{Guid.NewGuid():N}";

    public string CadenaConexion =>
        new SqlConnectionStringBuilder(Servidor) { InitialCatalog = _baseDatos }.ConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:OsmiozVentas", CadenaConexion);
        builder.UseSetting("Jwt:Clave", ClaveJwt);
    }

    public async Task<HttpClient> ClienteAsync(string usuario)
    {
        var password = usuario == "admin" ? "Admin123!" : "Vendedor123!";
        var cliente = CreateClient();
        var respuesta = await cliente.PostAsJsonAsync("/api/auth/login", new LoginRequest(usuario, password));
        respuesta.EnsureSuccessStatusCode();
        var login = await respuesta.Content.ReadFromJsonAsync<LoginResponse>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return cliente;
    }

    /// <summary>Inserta un evento propio para que cada prueba controle su cupo.</summary>
    public async Task<int> CrearEventoAsync(int capacidad, decimal precio = 50m, bool activo = true, int dias = 30)
    {
        await using var conexion = new SqlConnection(CadenaConexion);
        await conexion.OpenAsync();
        await using var comando = new SqlCommand(
            """
            INSERT INTO dbo.Eventos (Nombre, FechaEvento, PrecioEntrada, CapacidadTotal, Activo)
            OUTPUT INSERTED.Id
            VALUES (N'Evento de prueba', DATEADD(DAY, @dias, SYSUTCDATETIME()), @precio, @capacidad, @activo)
            """, conexion);
        comando.Parameters.AddWithValue("@dias", dias);
        comando.Parameters.AddWithValue("@precio", precio);
        comando.Parameters.AddWithValue("@capacidad", capacidad);
        comando.Parameters.AddWithValue("@activo", activo);
        return (int)(await comando.ExecuteScalarAsync())!;
    }

    async Task IAsyncLifetime.InitializeAsync()
    {
        await EjecutarAsync(Servidor, $"CREATE DATABASE [{_baseDatos}]");
        foreach (var script in new[] { "01_esquema.sql", "02_procedimientos.sql", "03_datos_prueba.sql" })
        {
            var sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "database", script));
            foreach (var lote in Regex.Split(sql, @"^\s*GO\s*$", RegexOptions.Multiline))
            {
                if (!string.IsNullOrWhiteSpace(lote))
                    await EjecutarAsync(CadenaConexion, lote);
            }
        }
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await EjecutarAsync(Servidor,
            $"ALTER DATABASE [{_baseDatos}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_baseDatos}]");
    }

    private static async Task EjecutarAsync(string cadena, string sql)
    {
        await using var conexion = new SqlConnection(cadena);
        await conexion.OpenAsync();
        await using var comando = new SqlCommand(sql, conexion);
        await comando.ExecuteNonQueryAsync();
    }
}
