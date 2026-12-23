using DesafioBcra.Application.Interfaces;
using DesafioBcra.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DesafioBcra.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IClienteService, ClienteService>();
        services.AddScoped<ICuentaService, CuentaService>();

        return services;
    }
}
