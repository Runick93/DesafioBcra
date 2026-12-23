using System.Net;
using System.Text;
using DesafioBcra.Domain.Exceptions;
using DesafioBcra.Domain.Interfaces;
using DesafioBcra.Infrastructure;
using DesafioBcra.Infrastructure.Bcra;
using DesafioBcra.Infrastructure.HealthChecks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DesafioBcra.Tests.Resilience;

public sealed class BcraResilienceTests
{
    private const string Cuit = "20301234567";
    private const string ValidBcraJson = """
        {
          "status": 200,
          "results": {
            "identificacion": 20301234567,
            "denominacion": "SIMPSON HOMERO",
            "periodos": []
          }
        }
        """;

    /// <summary>
    /// Verifica la política de reintentos (Retry): ante dos respuestas HTTP 500 consecutivas del BCRA,
    /// Polly reintenta automáticamente y devuelve el resultado exitoso en el tercer intento.
    /// </summary>
    [Fact]
    public async Task Retry_FallaDosVecesYRecuperaEnTercero_DevuelveResultadoExitoso()
    {
        int calls = 0;
        var handler = new StubHttpMessageHandler(_ =>
        {
            calls++;
            if (calls <= 2)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
                {
                    Content = new StringContent("error")
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(ValidBcraJson, Encoding.UTF8, "application/json")
            });
        });

        using var provider = BuildProvider(handler, retryCount: 2, cbFailures: 10, timeoutSeconds: 5);
        var client = provider.GetRequiredService<IBcraClient>();

        var result = await client.ObtenerDeudasAsync(Cuit);

        Assert.NotNull(result);
        Assert.Equal("SIMPSON HOMERO", result.Denominacion);
        Assert.Equal(3, calls);
    }

    /// <summary>
    /// Verifica el Circuit Breaker: tras alcanzar el umbral de fallos consecutivos, el circuito se abre,
    /// rechaza nuevas llamadas sin invocar el <see cref="HttpMessageHandler"/> y <see cref="BcraHealthCheck"/>
    /// reporta estado <see cref="HealthStatus.Unhealthy"/> reflejando el circuito abierto.
    /// </summary>
    [Fact]
    public async Task CircuitBreaker_TrasFallosRepetidos_AbreCircuitoYHealthCheckReportaUnhealthy()
    {
        int calls = 0;
        var handler = new StubHttpMessageHandler(_ =>
        {
            calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
            {
                Content = new StringContent("error")
            });
        });

        using var provider = BuildProvider(handler, retryCount: 0, cbFailures: 2, timeoutSeconds: 5, cbDurationSeconds: 30);
        var client = provider.GetRequiredService<IBcraClient>();
        var circuitState = provider.GetRequiredService<IBcraCircuitBreakerState>();

        // 2 fallos consecutivos abren el circuito
        await Assert.ThrowsAsync<BcraApiException>(() => client.ObtenerDeudasAsync(Cuit));
        await Assert.ThrowsAsync<BcraApiException>(() => client.ObtenerDeudasAsync(Cuit));

        Assert.Equal(BcraCircuitState.Open, circuitState.State);
        int callsWhenOpened = calls;

        // Siguiente llamada es rechazada inmediatamente sin invocar el handler HTTP
        await Assert.ThrowsAsync<BcraApiException>(() => client.ObtenerDeudasAsync(Cuit));
        Assert.Equal(callsWhenOpened, calls);

        // El health check refleja el circuito abierto sin pegarle a la red
        var healthCheck = new BcraHealthCheck(
            provider.GetRequiredService<IHttpClientFactory>(),
            circuitState);
        var health = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, health.Status);
        Assert.Contains("OPEN", health.Description, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifica la política de Timeout por intento: si el BCRA demora más que <c>TimeoutSeconds</c>,
    /// Polly cancela el request y <see cref="BcraClient"/> lanza <see cref="BcraApiException"/> por timeout.
    /// </summary>
    [Fact]
    public async Task Timeout_RespuestaDemorada_LanzaBcraApiExceptionPorTimeout()
    {
        var handler = new StubHttpMessageHandler(async ct =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        using var provider = BuildProvider(handler, retryCount: 0, cbFailures: 10, timeoutSeconds: 1);
        var client = provider.GetRequiredService<IBcraClient>();

        var ex = await Assert.ThrowsAsync<BcraApiException>(() => client.ObtenerDeudasAsync(Cuit));
        Assert.Contains("Timeout", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static ServiceProvider BuildProvider(
        HttpMessageHandler handler,
        int retryCount,
        int cbFailures,
        int timeoutSeconds,
        int cbDurationSeconds = 30)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["BcraApi:BaseAddress"] = "https://bcra.test/deudas/",
                ["BcraApi:TimeoutSeconds"] = timeoutSeconds.ToString(),
                ["BcraApi:RetryCount"] = retryCount.ToString(),
                ["BcraApi:RetryBaseDelayMilliseconds"] = "50",
                ["BcraApi:CircuitBreakerFailures"] = cbFailures.ToString(),
                ["BcraApi:CircuitBreakerDurationSeconds"] = cbDurationSeconds.ToString(),
                ["Database:ConnectionString"] = "Data Source=:memory:",
                ["Database:CommandTimeoutSeconds"] = "5",
                ["CacheOptions:BcraExpirationSeconds"] = "60"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(config);
        services.AddHttpClient<BcraClient>()
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        return services.BuildServiceProvider();
    }

    private sealed class StubHttpMessageHandler(Func<CancellationToken, Task<HttpResponseMessage>> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => responder(cancellationToken);
    }
}
