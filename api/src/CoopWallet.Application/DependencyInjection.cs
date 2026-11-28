using CoopWallet.Application.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CoopWallet.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<OtpService>();
        services.AddScoped<AuthService>();
        services.AddScoped<CuentaService>();
        services.AddScoped<TransferenciaService>();
        services.AddScoped<PrestamoService>();
        services.AddScoped<AdminService>();
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
        return services;
    }
}
