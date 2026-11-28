using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CoopWallet.Tests.Integration;

/// <summary>Pruebas de integración de la API completa (SQLite temporal): verifican 200, 401 y 403.</summary>
public class ApiAuthorizationTests : IClassFixture<ApiAuthorizationTests.Factory>
{
    public class Factory : WebApplicationFactory<Program>
    {
        private readonly string _db = Path.Combine(Path.GetTempPath(), $"coopwallet-test-{Guid.NewGuid():N}.db");

        public Factory()
        {
            Environment.SetEnvironmentVariable("Jwt__Key", "clave-de-pruebas-0123456789-0123456789");
            Environment.SetEnvironmentVariable("ConnectionStrings__Default", $"Data Source={_db}");
            Environment.SetEnvironmentVariable("Database__Provider", "Sqlite");
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Testing");
    }

    private readonly HttpClient _client;
    public ApiAuthorizationTests(Factory factory) => _client = factory.CreateClient();

    private async Task<string> LoginAsync(string email)
    {
        var res = await _client.PostAsJsonAsync("/api/auth/login", new { email, password = "CoopWallet2026!" });
        res.EnsureSuccessStatusCode();
        var json = await res.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("data").GetProperty("accessToken").GetString()!;
    }

    [Fact]
    public async Task GetCuentas_SinToken_Devuelve401()
    {
        var res = await _client.GetAsync("/api/cuentas");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task GetCuentas_ComoSocio_Devuelve200()
    {
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/cuentas");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAsync("maria@coopwallet.hn"));
        var res = await _client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    /// <summary>Prueba de autorización: un Socio que llama al reporte del Administrador recibe 403.</summary>
    [Fact]
    public async Task AdminTransacciones_ComoSocio_Devuelve403()
    {
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/admin/transacciones");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAsync("carlos@coopwallet.hn"));
        var res = await _client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task ResolverPrestamo_ComoAdmin_Devuelve403()
    {
        var req = new HttpRequestMessage(HttpMethod.Patch, $"/api/prestamos/solicitudes/{Guid.NewGuid()}")
        {
            Content = JsonContent.Create(new { aprobar = true, comentario = "x" })
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await LoginAsync("admin@coopwallet.hn"));
        var res = await _client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }
}
