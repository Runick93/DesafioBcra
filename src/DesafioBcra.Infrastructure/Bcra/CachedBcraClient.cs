using DesafioBcra.Domain.Interfaces;
using DesafioBcra.Domain.Models;
using DesafioBcra.Infrastructure.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DesafioBcra.Infrastructure.Bcra;

/// <summary>
/// Decorador de <see cref="IBcraClient"/> que guarda en <see cref="IMemoryCache"/>
/// la situación crediticia por CUIT. Solo se cachean respuestas con datos.
/// </summary>
public sealed class CachedBcraClient : IBcraClient
{
    private readonly IBcraClient _inner;
    private readonly IMemoryCache _cache;
    private readonly CacheOptions _options;
    private readonly ILogger<CachedBcraClient> _logger;

    public CachedBcraClient(
        IBcraClient inner,
        IMemoryCache cache,
        IOptions<CacheOptions> options,
        ILogger<CachedBcraClient> logger)
    {
        _inner = inner;
        _cache = cache;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<SituacionCrediticia?> ObtenerDeudasAsync(string cuit, CancellationToken cancellationToken = default)
    {
        var key = $"bcra:deudas:{cuit}";

        if (_cache.TryGetValue(key, out SituacionCrediticia? cached))
        {
            _logger.LogInformation("Cache HIT for BCRA CUIT {Cuit}", cuit);
            return cached;
        }

        _logger.LogInformation("Cache MISS for BCRA CUIT {Cuit}", cuit);
        var result = await _inner.ObtenerDeudasAsync(cuit, cancellationToken);

        if (result is not null)
        {
            _cache.Set(key, result, TimeSpan.FromSeconds(_options.BcraExpirationSeconds));
        }

        return result;
    }
}
