using Dapper;
using DesafioBcra.Domain.Interfaces;
using DesafioBcra.Infrastructure.Bcra;
using DesafioBcra.Infrastructure.HealthChecks;
using DesafioBcra.Infrastructure.Observability;
using DesafioBcra.Infrastructure.Options;
using DesafioBcra.Infrastructure.Persistence;
using DesafioBcra.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;

namespace DesafioBcra.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure( this IServiceCollection services, IConfiguration configuration)
    {
        SqlMapper.AddTypeHandler(new SqliteDecimalTypeHandler());

        services.AddValidatedOptions<BcraApiOptions>(configuration, BcraApiOptions.SectionName);
        services.AddValidatedOptions<DatabaseOptions>(configuration, DatabaseOptions.SectionName);
        services.AddValidatedOptions<CacheOptions>(configuration, CacheOptions.SectionName);

        services.AddMemoryCache();
        services.AddSingleton<ICorrelationIdAccessor, CorrelationIdAccessor>();
        services.AddTransient<CorrelationIdDelegatingHandler>();
        services.AddSingleton<IBcraCircuitBreakerState, BcraCircuitBreakerState>();
        services.AddSingleton<IDbConnectionFactory, SqliteConnectionFactory>();
        services.AddScoped<IClienteRepository, ClienteRepository>();
        services.AddScoped<ICuentaRepository, CuentaRepository>();

        services.AddHttpClient(BcraHealthCheck.HttpClientName, (sp, client) =>
        {
            BcraApiOptions options = sp.GetRequiredService<IOptions<BcraApiOptions>>().Value;
            string baseAddress = options.BaseAddress.EndsWith('/')
                ? options.BaseAddress
                : $"{options.BaseAddress}/";
            client.BaseAddress = new Uri(baseAddress);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        }).AddHttpMessageHandler<CorrelationIdDelegatingHandler>();

        services.AddHealthChecks()
            .AddCheck<SqliteHealthCheck>("sqlite")
            .AddCheck<BcraHealthCheck>("bcra");

        services.AddHttpClient<BcraClient>((sp, client) =>
        {
            BcraApiOptions options = sp.GetRequiredService<IOptions<BcraApiOptions>>().Value;
            string baseAddress = options.BaseAddress.EndsWith('/')
                ? options.BaseAddress
                : $"{options.BaseAddress}/";
            client.BaseAddress = new Uri(baseAddress);
            client.Timeout = Timeout.InfiniteTimeSpan;
        })
        .AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
        .AddResilienceHandler("bcra-resilience", (builder, context) =>
        {
            BcraApiOptions options = context.ServiceProvider.GetRequiredService<IOptions<BcraApiOptions>>().Value;
            IBcraCircuitBreakerState circuitState = context.ServiceProvider.GetRequiredService<IBcraCircuitBreakerState>();
            ILogger<BcraClient> logger = context.ServiceProvider.GetRequiredService<ILogger<BcraClient>>();

            if (options.RetryCount > 0)
            {
                builder.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = options.RetryCount,
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    Delay = TimeSpan.FromMilliseconds(options.RetryBaseDelayMilliseconds),
                    OnRetry = args =>
                    {
                        logger.LogWarning(
                            args.Outcome.Exception,
                            "BCRA retry attempt {AttemptNumber}/{MaxRetries} after {DelayMs} ms (HTTP {StatusCode})",
                            args.AttemptNumber + 1,
                            options.RetryCount,
                            Math.Round(args.RetryDelay.TotalMilliseconds),
                            (int?)args.Outcome.Result?.StatusCode);
                        return ValueTask.CompletedTask;
                    }
                });
            }

            builder.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
            {
                MinimumThroughput = Math.Max(2, options.CircuitBreakerFailures),
                FailureRatio = 1.0,
                SamplingDuration = TimeSpan.FromSeconds(Math.Max(30, options.TimeoutSeconds * 3)),
                BreakDuration = TimeSpan.FromSeconds(options.CircuitBreakerDurationSeconds),
                OnOpened = args =>
                {
                    string reason = args.Outcome.Exception?.Message
                        ?? $"HTTP {(int?)args.Outcome.Result?.StatusCode}";
                    circuitState.SetState(BcraCircuitState.Open, reason);
                    logger.LogError(
                        args.Outcome.Exception,
                        "BCRA circuit breaker OPENED for {BreakDurationSeconds}s. Reason: {Reason}",
                        options.CircuitBreakerDurationSeconds,
                        reason);
                    return ValueTask.CompletedTask;
                },
                OnHalfOpened = _ =>
                {
                    circuitState.SetState(BcraCircuitState.HalfOpen, "Probing BCRA availability");
                    logger.LogWarning("BCRA circuit breaker HALF-OPEN. Testing next request.");
                    return ValueTask.CompletedTask;
                },
                OnClosed = _ =>
                {
                    circuitState.SetState(BcraCircuitState.Closed);
                    logger.LogInformation("BCRA circuit breaker CLOSED. Normal operation restored.");
                    return ValueTask.CompletedTask;
                }
            });

            builder.AddTimeout(new HttpTimeoutStrategyOptions
            {
                Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds)
            });
        });

        services.AddTransient<IBcraClient>(sp => new CachedBcraClient(
            sp.GetRequiredService<BcraClient>(),
            sp.GetRequiredService<IMemoryCache>(),
            sp.GetRequiredService<IOptions<CacheOptions>>(),
            sp.GetRequiredService<ILogger<CachedBcraClient>>()));

        return services;
    }

    private static IServiceCollection AddValidatedOptions<TOptions>(this IServiceCollection services, IConfiguration configuration, string sectionName) where TOptions : class
    {
        services.AddOptions<TOptions>()
            .Bind(configuration.GetSection(sectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}