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
                $"BCRA circuit breaker is OPEN. Last reason: {circuitBreakerState.LastReason ?? "repeated failures"}.",
                data: data);
        }

        if (circuitBreakerState.State == BcraCircuitState.HalfOpen)
        {
            return HealthCheckResult.Degraded(
                "BCRA circuit breaker is HALF-OPEN (probing recovery).",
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
                    $"BCRA API returned HTTP {(int)response.StatusCode} (circuit: {circuitBreakerState.State}).",
                    data: data);
            }

            return HealthCheckResult.Healthy(
                $"BCRA API is reachable (HTTP {(int)response.StatusCode}, circuit: {circuitBreakerState.State}).",
                data: data);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy(
                $"BCRA API health check timed out (circuit: {circuitBreakerState.State}).",
                ex,
                data);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                $"BCRA API is unreachable (circuit: {circuitBreakerState.State}).",
                ex,
                data);
        }
    }
}
