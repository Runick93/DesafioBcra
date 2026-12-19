using DesafioBcra.Domain.Interfaces;
using DesafioBcra.Infrastructure.Bcra;
using DesafioBcra.Infrastructure.Options;
using DesafioBcra.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DesafioBcra.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddValidatedOptions<BcraApiOptions>(configuration, BcraApiOptions.SectionName);
        services.AddValidatedOptions<DatabaseOptions>(configuration, DatabaseOptions.SectionName);
        services.AddValidatedOptions<CacheOptions>(configuration, CacheOptions.SectionName);

        services.AddMemoryCache();
        services.AddSingleton<IDbConnectionFactory, SqliteConnectionFactory>();

        services.AddHttpClient<IBcraClient, BcraClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<BcraApiOptions>>().Value;
            var baseAddress = options.BaseAddress.EndsWith('/')
                ? options.BaseAddress
                : $"{options.BaseAddress}/";
            client.BaseAddress = new Uri(baseAddress);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        return services;
    }

    private static IServiceCollection AddValidatedOptions<TOptions>(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName)
        where TOptions : class
    {
        services.AddOptions<TOptions>()
            .Bind(configuration.GetSection(sectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}
