using CoopWallet.Application.Abstractions;
using CoopWallet.Infrastructure.Persistence;
using CoopWallet.Infrastructure.Repositories;
using CoopWallet.Infrastructure.Security;
using CoopWallet.Infrastructure.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CoopWallet.Infrastructure;

public static class DependencyInjection
{
    // Errores transitorios de Azure SQL al conectar (40613 = base pausada o reanudándose). Espera total ~3 minutos.
    private static readonly SqlRetryLogicBaseProvider SqlOpenRetry = SqlConfigurableRetryFactory.CreateExponentialRetryProvider(
        new SqlRetryLogicOption
        {
            NumberOfTries = 10,
            DeltaTime = TimeSpan.FromSeconds(5),
            MaxTimeInterval = TimeSpan.FromSeconds(30),
            TransientErrors = [40613, 40197, 40501, 49918, 49919, 49920, 4060, 4221, 10928, 10929, 10053, 10054, 10060, 233, 64, 20]
        });

    /// <summary>Registra EF Core (SQLite o SQL Server según Database__Provider), repositorios y servicios externos.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var provider = config["Database:Provider"] ?? "Sqlite";
        var cs = config.GetConnectionString("Default") ?? "Data Source=coopwallet.db";

        services.AddDbContext<AppDbContext>(o =>
        {
            if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
                // Sin EnableRetryOnFailure: no admite las transacciones manuales de UnitOfWork (transferencias).
                // En su lugar se reintenta solo la APERTURA de la conexión: la base gratuita de Azure SQL se pausa
                // sin uso y responde 40613 ("no disponible") mientras despierta. Los comandos no se reintentan.
                o.UseSqlServer(new SqlConnection(cs) { RetryLogicProvider = SqlOpenRetry }, contextOwnsConnection: true,
                    sql => sql.MigrationsHistoryTable("__EFMigrationsHistory"));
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
