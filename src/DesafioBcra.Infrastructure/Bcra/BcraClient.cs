using System.Diagnostics;
using System.Net;
using System.Text.Json;
using DesafioBcra.Domain.Exceptions;
using DesafioBcra.Domain.Interfaces;
using DesafioBcra.Domain.Models;
using Microsoft.Extensions.Logging;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace DesafioBcra.Infrastructure.Bcra;

public sealed class BcraClient : IBcraClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly ILogger<BcraClient> _logger;

    public BcraClient(HttpClient httpClient, ILogger<BcraClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<SituacionCrediticia?> ObtenerDeudasAsync(string cuit, CancellationToken cancellationToken = default)
    {
        if (cuit is null || cuit.Length != 11 || !cuit.All(char.IsAsciiDigit))
        {
            throw new ArgumentException("El CUIT debe tener 11 dígitos numéricos.", nameof(cuit));
        }

        Uri? url = new Uri(_httpClient.BaseAddress!, cuit);
        _logger.LogInformation("BCRA request: GET {Url}", url);

        Stopwatch stopwatch = Stopwatch.StartNew();
        try
        {
            using var response = await _httpClient.GetAsync(url, cancellationToken);
            string? body = await response.Content.ReadAsStringAsync(cancellationToken);
            stopwatch.Stop();

            _logger.LogInformation("BCRA response: {StatusCode} for {Url} in {ElapsedMs} ms", (int)response.StatusCode, url, stopwatch.ElapsedMilliseconds);
            _logger.LogDebug("BCRA response body: {Body}", body);

            if (response.StatusCode == HttpStatusCode.NotFound)     
                { return null; }

            if (!response.IsSuccessStatusCode)
            {
                string? detail = TryReadErrorMessages(body);
                throw new BcraApiException($"El BCRA respondió {(int)response.StatusCode}{detail}", (int)response.StatusCode);
            }

            BcraEnvelope? envelope = JsonSerializer.Deserialize<BcraEnvelope>(body, JsonOptions);
            return envelope?.Results ?? throw new BcraApiException("La respuesta del BCRA no contiene resultados.", (int)response.StatusCode);
        }
        catch (BcraApiException)
        {
            throw;
        }
        catch (BrokenCircuitException ex)
        {
            _logger.LogWarning(ex, "BCRA circuit breaker is OPEN: rejecting GET {Url}", url);
            throw new BcraApiException("El circuito hacia el BCRA está abierto por fallos repetidos. Intente nuevamente más tarde.", innerException: ex);
        }
        catch (TimeoutRejectedException ex)
        {
            _logger.LogError(ex, "BCRA request timed out by resilience policy: GET {Url} after {ElapsedMs} ms", url, stopwatch.ElapsedMilliseconds);
            throw new BcraApiException("Timeout al consultar el BCRA.", innerException: ex);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException ex)
        {
            _logger.LogError(ex, "BCRA request timed out: GET {Url} after {ElapsedMs} ms", url, stopwatch.ElapsedMilliseconds);
            throw new BcraApiException("Timeout al consultar el BCRA.", innerException: ex);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "BCRA request failed: GET {Url}", url);
            throw new BcraApiException("No se pudo conectar con el BCRA.", innerException: ex);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "BCRA response could not be parsed: GET {Url}", url);
            throw new BcraApiException("La respuesta del BCRA no tiene el formato esperado.", innerException: ex);
        }
    }

    private static string TryReadErrorMessages(string body)
    {
        try
        {
            BcraEnvelope? envelope = JsonSerializer.Deserialize<BcraEnvelope>(body, JsonOptions);
            return envelope?.ErrorMessages is { Count: > 0 } messages ? $": {string.Join(" ", messages)}" : string.Empty;
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }

    private sealed record BcraEnvelope(SituacionCrediticia? Results, List<string>? ErrorMessages);
}