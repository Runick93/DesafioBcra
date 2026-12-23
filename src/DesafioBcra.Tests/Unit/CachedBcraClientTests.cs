using DesafioBcra.Domain.Exceptions;
using DesafioBcra.Domain.Interfaces;
using DesafioBcra.Domain.Models;
using DesafioBcra.Infrastructure.Bcra;
using DesafioBcra.Infrastructure.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace DesafioBcra.Tests.Unit;

public sealed class CachedBcraClientTests
{
    private const string Cuit = "20301234567";

    /// <summary>
    /// Verifica el comportamiento Cache MISS / Cache HIT: el primer request consulta al cliente BCRA
    /// y el segundo request para el mismo CUIT se resuelve desde memoria sin volver a llamar al BCRA.
    /// </summary>
    [Fact]
    public async Task ObtenerDeudasAsync_SegundoRequestMismoCuit_UsaCacheYNoLlamaAlInner()
    {
        var inner = new Mock<IBcraClient>();
        var expected = new SituacionCrediticia(20301234567, "SIMPSON HOMERO", []);
        inner.Setup(b => b.ObtenerDeudasAsync(Cuit, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var sut = new CachedBcraClient(
            inner.Object,
            cache,
            Options.Create(new CacheOptions { BcraExpirationSeconds = 60 }),
            NullLogger<CachedBcraClient>.Instance);

        var first = await sut.ObtenerDeudasAsync(Cuit);
        var second = await sut.ObtenerDeudasAsync(Cuit);

        Assert.Same(expected, first);
        Assert.Same(expected, second);
        inner.Verify(b => b.ObtenerDeudasAsync(Cuit, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Verifica que una respuesta <c>null</c> (CUIT sin datos / 404 en el BCRA) no se guarde en cache,
    /// por lo que un segundo request vuelve a consultar al cliente interno.
    /// </summary>
    [Fact]
    public async Task ObtenerDeudasAsync_RespuestaNull_NoSeCachea()
    {
        var inner = new Mock<IBcraClient>();
        inner.Setup(b => b.ObtenerDeudasAsync(Cuit, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SituacionCrediticia?)null);

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var sut = new CachedBcraClient(
            inner.Object,
            cache,
            Options.Create(new CacheOptions { BcraExpirationSeconds = 60 }),
            NullLogger<CachedBcraClient>.Instance);

        await sut.ObtenerDeudasAsync(Cuit);
        await sut.ObtenerDeudasAsync(Cuit);

        inner.Verify(b => b.ObtenerDeudasAsync(Cuit, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    /// <summary>
    /// Verifica la estrategia de fallback: si el cache principal expiró y el BCRA falla con
    /// <see cref="BcraApiException"/>, devuelve el último dato cacheado vencido (stale fallback).
    /// </summary>
    [Fact]
    public async Task ObtenerDeudasAsync_FalloBcraConCacheVencido_DevuelveStaleFallback()
    {
        var inner = new Mock<IBcraClient>();
        var cachedData = new SituacionCrediticia(20301234567, "SIMPSON HOMERO", []);
        inner.SetupSequence(b => b.ObtenerDeudasAsync(Cuit, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedData)
            .ThrowsAsync(new BcraApiException("BCRA caído", 503));

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var sut = new CachedBcraClient(
            inner.Object,
            cache,
            Options.Create(new CacheOptions { BcraExpirationSeconds = 60 }),
            NullLogger<CachedBcraClient>.Instance);

        // 1ra llamada: llena cache y stale cache
        var first = await sut.ObtenerDeudasAsync(Cuit);
        Assert.Same(cachedData, first);

        // Simula expiración del cache principal dejando el stale
        cache.Remove($"bcra:deudas:{Cuit}");

        // 2da llamada: BCRA falla -> fallback devuelve dato stale
        var fallback = await sut.ObtenerDeudasAsync(Cuit);
        Assert.Same(cachedData, fallback);
    }

    /// <summary>
    /// Verifica que si el BCRA falla y no existe ningún dato previo en cache se propague
    /// <see cref="BcraApiException"/> para que la API responda HTTP 503 controlado.
    /// </summary>
    [Fact]
    public async Task ObtenerDeudasAsync_FalloBcraSinCachePrevio_PropagaBcraApiException()
    {
        var inner = new Mock<IBcraClient>();
        inner.Setup(b => b.ObtenerDeudasAsync(Cuit, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BcraApiException("BCRA caído", 503));

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var sut = new CachedBcraClient(
            inner.Object,
            cache,
            Options.Create(new CacheOptions { BcraExpirationSeconds = 60 }),
            NullLogger<CachedBcraClient>.Instance);

        await Assert.ThrowsAsync<BcraApiException>(() => sut.ObtenerDeudasAsync(Cuit));
    }
}
