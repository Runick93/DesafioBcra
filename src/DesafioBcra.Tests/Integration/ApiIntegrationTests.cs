using System.Net;
using System.Net.Http.Json;
using System.Text;
using DesafioBcra.Api;
using DesafioBcra.Application.DTOs;
using DesafioBcra.Infrastructure.Bcra;
using DesafioBcra.Infrastructure.HealthChecks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DesafioBcra.Tests.Integration;

public sealed class ApiIntegrationTests : IAsyncLifetime
{
    private const string CorrelationHeader = "X-Correlation-ID";
    private string _dbPath = string.Empty;
    private TestApiFactory _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"desafiobcra-test-{Guid.NewGuid():N}.db");
        await InitializeDatabaseAsync(_dbPath);

        _factory = new TestApiFactory(_dbPath);
        _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();

        SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath))
        {
            File.Delete(_dbPath);
        }
    }

    /// <summary>
    /// Verifica de punta a punta que <c>GET /api/v1/clientes</c> devuelva HTTP 200 con los 4 clientes
    /// cargados por <c>seed.sql</c> y genere el header <c>X-Correlation-ID</c> en la respuesta.
    /// </summary>
    [Fact]
    public async Task GetClientes_DevuelveListaSeedYHeaderCorrelationId()
    {
        var response = await _client.GetAsync("/api/v1/clientes");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues(CorrelationHeader, out var values));
        Assert.False(string.IsNullOrWhiteSpace(values.First()));

        var clientes = await response.Content.ReadFromJsonAsync<List<ClienteDto>>();
        Assert.NotNull(clientes);
        Assert.Equal(4, clientes.Count);
    }

    /// <summary>
    /// Verifica de punta a punta que <c>GET /api/v1/clientes/{cuit}</c> devuelva el cliente con sus cuentas
    /// y la situación crediticia del BCRA mockeado, propagando el <c>X-Correlation-ID</c> entrante
    /// tanto en la llamada saliente al BCRA como en el header de respuesta.
    /// </summary>
    [Fact]
    public async Task GetClientePorCuit_DevuelveDetalleYPropagaCorrelationIdAlBcra()
    {
        const string cuit = "20301234567";
        const string correlationId = "test-corr-12345";

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/clientes/{cuit}");
        request.Headers.Add(CorrelationHeader, correlationId);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(correlationId, response.Headers.GetValues(CorrelationHeader).First());
        Assert.Equal(correlationId, _factory.LastBcraCorrelationId);

        var detalle = await response.Content.ReadFromJsonAsync<ClienteDetalleDto>();
        Assert.NotNull(detalle);
        Assert.Equal("Homero", detalle.Nombre);
        Assert.Equal(2, detalle.Cuentas.Count);
        Assert.NotNull(detalle.SituacionBcra);
        Assert.Equal("SIMPSON HOMERO", detalle.SituacionBcra.Denominacion);
    }

    /// <summary>
    /// Verifica que <c>GET /api/v1/clientes/{cuit}</c> con un CUIT de formato inválido
    /// devuelva HTTP 400 Bad Request a través del manejador global de excepciones.
    /// </summary>
    [Fact]
    public async Task GetClientePorCuit_CuitInvalido_Devuelve400()
    {
        var response = await _client.GetAsync("/api/v1/clientes/123");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Verifica de punta a punta que <c>GET /api/v1/cuentas/1</c> devuelva HTTP 200 con los datos
    /// de la cuenta y sus 4 movimientos cargados en SQLite.
    /// </summary>
    [Fact]
    public async Task GetCuentaPorId_DevuelveCuentaConMovimientos()
    {
        var response = await _client.GetAsync("/api/v1/cuentas/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cuenta = await response.Content.ReadFromJsonAsync<CuentaDetalleDto>();
        Assert.NotNull(cuenta);
        Assert.Equal(1, cuenta.Id);
        Assert.Equal(4, cuenta.Movimientos.Count);
    }

    /// <summary>
    /// Verifica que <c>GET /api/v1/health/status</c> devuelva HTTP 200 informando el estado
    /// saludable de los servicios <c>sqlite</c> y <c>bcra</c>.
    /// </summary>
    [Fact]
    public async Task GetHealthStatus_Devuelve200ConServiciosHealthy()
    {
        var response = await _client.GetAsync("/api/v1/health/status");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"sqlite\"", body);
        Assert.Contains("\"bcra\"", body);
        Assert.Contains("\"Healthy\"", body);
    }

    private static async Task InitializeDatabaseAsync(string dbPath)
    {
        string repoRoot = FindRepoRoot();
        string masterSql = await File.ReadAllTextAsync(Path.Combine(repoRoot, "database", "masterSQL.sql"));
        string seedSql = await File.ReadAllTextAsync(Path.Combine(repoRoot, "database", "seed.sql"));

        await using var conn = new SqliteConnection($"Data Source={dbPath}");
        await conn.OpenAsync();

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = masterSql;
            await cmd.ExecuteNonQueryAsync();
        }

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = seedSql;
            await cmd.ExecuteNonQueryAsync();
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "database")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("No se encontró la carpeta 'database' en los directorios superiores.");
    }

    private sealed class TestApiFactory(string dbPath) : WebApplicationFactory<Program>
    {
        public string? LastBcraCorrelationId { get; private set; }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Database:ConnectionString"] = $"Data Source={dbPath}",
                    ["BcraApi:BaseAddress"] = "https://bcra.test/deudas/",
                    ["BcraApi:TimeoutSeconds"] = "5",
                    ["BcraApi:RetryCount"] = "1",
                    ["BcraApi:CircuitBreakerFailures"] = "5",
                    ["BcraApi:CircuitBreakerDurationSeconds"] = "30"
                });
            });

            builder.ConfigureServices(services =>
            {
                services.AddHttpClient<BcraClient>()
                    .ConfigurePrimaryHttpMessageHandler(() => new MockBcraHandler(id => LastBcraCorrelationId = id));

                services.AddHttpClient(BcraHealthCheck.HttpClientName)
                    .ConfigurePrimaryHttpMessageHandler(() => new MockBcraHandler(_ => { }));
            });
        }
    }

    private sealed class MockBcraHandler(Action<string?> onCorrelationId) : HttpMessageHandler
    {
        private const string BcraJson = """
            {
              "status": 200,
              "results": {
                "identificacion": 20301234567,
                "denominacion": "SIMPSON HOMERO",
                "periodos": []
              }
            }
            """;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string? correlationId = request.Headers.TryGetValues(CorrelationHeader, out var values)
                ? values.FirstOrDefault()
                : null;
            onCorrelationId(correlationId);

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(BcraJson, Encoding.UTF8, "application/json")
            });
        }
    }
}
