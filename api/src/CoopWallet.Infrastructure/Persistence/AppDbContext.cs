using CoopWallet.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoopWallet.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Socio> Socios => Set<Socio>();
    public DbSet<Cuenta> Cuentas => Set<Cuenta>();
    public DbSet<Movimiento> Movimientos => Set<Movimiento>();
    public DbSet<Transferencia> Transferencias => Set<Transferencia>();
    public DbSet<CodigoOtp> CodigosOtp => Set<CodigoOtp>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<SolicitudPrestamo> SolicitudesPrestamo => Set<SolicitudPrestamo>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Usuario>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Email).HasMaxLength(150).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(100).IsRequired();
            e.Property(x => x.Rol).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.FcmToken).HasMaxLength(300);
            e.HasOne(x => x.Socio).WithOne(s => s.Usuario).HasForeignKey<Usuario>(x => x.SocioId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Socio>(e =>
        {
            e.HasIndex(x => x.NumeroSocio).IsUnique();
            e.HasIndex(x => x.Identidad).IsUnique();
            e.Property(x => x.NumeroSocio).HasMaxLength(20).IsRequired();
            e.Property(x => x.Identidad).HasMaxLength(13).IsRequired();
            e.Property(x => x.NombreCompleto).HasMaxLength(150).IsRequired();
            e.Property(x => x.Telefono).HasMaxLength(20);
            e.Property(x => x.Direccion).HasMaxLength(250);
            e.Property(x => x.MotivoBloqueo).HasMaxLength(250);
        });

        b.Entity<Cuenta>(e =>
        {
            e.HasIndex(x => x.Numero).IsUnique();
            e.Property(x => x.Numero).HasMaxLength(20).IsRequired();
            e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Saldo).HasPrecision(18, 2);
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasOne(x => x.Socio).WithMany(s => s.Cuentas).HasForeignKey(x => x.SocioId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Movimiento>(e =>
        {
            e.HasIndex(x => new { x.CuentaId, x.Fecha });
            e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Monto).HasPrecision(18, 2);
            e.Property(x => x.SaldoResultante).HasPrecision(18, 2);
            e.Property(x => x.Descripcion).HasMaxLength(200);
            e.HasOne(x => x.Cuenta).WithMany(c => c.Movimientos).HasForeignKey(x => x.CuentaId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Transferencia>(e =>
        {
            e.HasIndex(x => new { x.UsuarioId, x.IdempotencyKey }).IsUnique();
            e.HasIndex(x => x.Referencia).IsUnique();
            e.HasIndex(x => x.Fecha);
            e.Property(x => x.Referencia).HasMaxLength(30);
            e.Property(x => x.IdempotencyKey).HasMaxLength(100);
            e.Property(x => x.Monto).HasPrecision(18, 2);
            e.Property(x => x.Descripcion).HasMaxLength(140);
            e.HasOne(x => x.CuentaOrigen).WithMany().HasForeignKey(x => x.CuentaOrigenId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaDestino).WithMany().HasForeignKey(x => x.CuentaDestinoId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<CodigoOtp>(e =>
        {
            e.HasIndex(x => new { x.UsuarioId, x.Proposito });
            e.Property(x => x.Proposito).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.CodigoHash).HasMaxLength(100);
        });

        b.Entity<RefreshToken>(e =>
        {
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.Property(x => x.ReemplazadoPorHash).HasMaxLength(64);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<SolicitudPrestamo>(e =>
        {
            e.HasIndex(x => x.Estado);
            e.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(15);
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(15);
            e.Property(x => x.Monto).HasPrecision(18, 2);
            e.Property(x => x.CuotaMensual).HasPrecision(18, 2);
            e.Property(x => x.TasaAnual).HasPrecision(5, 4);
            e.Property(x => x.Destino).HasMaxLength(250);
            e.Property(x => x.Comentario).HasMaxLength(500);
            e.HasOne(x => x.Socio).WithMany().HasForeignKey(x => x.SocioId).OnDelete(DeleteBehavior.Restrict);
        });

        // Todas las fechas se guardan en UTC; al leerlas se marcan como UTC para que el JSON incluya la "Z".
        var utc = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
            v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(), v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        var utcNullable = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime?, DateTime?>(
            v => v.HasValue ? (v.Value.Kind == DateTimeKind.Utc ? v : v.Value.ToUniversalTime()) : v,
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
        foreach (var entity in b.Model.GetEntityTypes())
            foreach (var p in entity.GetProperties())
            {
                if (p.ClrType == typeof(DateTime)) p.SetValueConverter(utc);
                else if (p.ClrType == typeof(DateTime?)) p.SetValueConverter(utcNullable);
            }

        // SQLite no soporta decimal de forma nativa: se guarda como TEXT y no puede usarse en ORDER BY / SUM en servidor.
        if (Database.IsSqlite())
        {
            foreach (var entity in b.Model.GetEntityTypes())
                foreach (var p in entity.GetProperties().Where(p => p.ClrType == typeof(decimal)))
                    p.SetProviderClrType(typeof(double));
        }
    }
}
