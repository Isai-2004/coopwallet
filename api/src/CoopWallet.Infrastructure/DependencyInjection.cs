using CoopWallet.Application.Abstractions;
using CoopWallet.Infrastructure.Persistence;
using CoopWallet.Infrastructure.Repositories;
using CoopWallet.Infrastructure.Security;
using CoopWallet.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CoopWallet.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registra EF Core (SQLite o SQL Server según Database__Provider), repositorios y servicios externos.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var provider = config["Database:Provider"] ?? "Sqlite";
        var cs = config.GetConnectionString("Default") ?? "Data Source=coopwallet.db";

        services.AddDbContext<AppDbContext>(o =>
        {
            if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
                // Sin EnableRetryOnFailure: no admite las transacciones manuales de UnitOfWork (transferencias).
                // Los reintentos al abrir la conexión se configuran en la cadena (ConnectRetryCount / ConnectRetryInterval).
                o.UseSqlServer(cs, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory"));
            else
                o.UseSqlite(cs);
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<ISocioRepository, SocioRepository>();
        services.AddScoped<ICuentaRepository, CuentaRepository>();
        services.AddScoped<IMovimientoRepository, MovimientoRepository>();
        services.AddScoped<ITransferenciaRepository, TransferenciaRepository>();
        services.AddScoped<IOtpRepository, OtpRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ISolicitudPrestamoRepository, SolicitudPrestamoRepository>();

        services.Configure<JwtOptions>(config.GetSection(JwtOptions.Section));
        services.Configure<SmtpOptions>(config.GetSection(SmtpOptions.Section));
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IOtpGenerator, RandomOtpGenerator>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<IPushNotificationService, FcmPushNotificationService>();
        return services;
    }
}
