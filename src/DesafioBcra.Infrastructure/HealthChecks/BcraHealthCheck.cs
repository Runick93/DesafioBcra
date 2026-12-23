using DesafioBcra.Infrastructure.Bcra;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DesafioBcra.Infrastructure.HealthChecks;

public sealed class BcraHealthCheck(
    IHttpClientFactory httpClientFactory,
    IBcraCircuitBreakerState circuitBreakerState) : IHealthCheck
{
    public const string HttpClientName = "BcraHealthCheck";

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var data = new Dictionary<string, object>
        {
            ["circuitState"] = circuitBreakerState.State.ToString()
        };

        if (circuitBreakerState.LastStateChangeUtc is { } lastChange)
        {
            data["lastCircuitChangeUtc"] = lastChange.ToString("O");
        }

        if (circuitBreakerState.State == BcraCircuitState.Open)
        {
            return HealthCheckResult.Unhealthy(
                $"El circuit breaker de BCRA está ABIERTO. Último motivo: {circuitBreakerState.LastReason ?? "fallos repetidos"}.",
                data: data);
        }

        if (circuitBreakerState.State == BcraCircuitState.HalfOpen)
        {
            return HealthCheckResult.Degraded(
                "El circuit breaker de BCRA está SEMI-ABIERTO (verificando recuperación).",
                data: data);
        }

        try
        {
            var client = httpClientFactory.CreateClient(HttpClientName);
            using var request = new HttpRequestMessage(HttpMethod.Get, string.Empty);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            if ((int)response.StatusCode >= 500)
            {
                return HealthCheckResult.Unhealthy(
                    $"La API del BCRA devolvió HTTP {(int)response.StatusCode} (circuito: {circuitBreakerState.State}).",
                    data: data);
            }

            return HealthCheckResult.Healthy(
                $"La API del BCRA está disponible (HTTP {(int)response.StatusCode}, circuito: {circuitBreakerState.State}).",
                data: data);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy(
                $"El chequeo de salud de la API del BCRA agotó el tiempo de espera (circuito: {circuitBreakerState.State}).",
                ex,
                data);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                $"No se puede conectar con la API del BCRA (circuito: {circuitBreakerState.State}).",
                ex,
                data);
        }
    }
}
