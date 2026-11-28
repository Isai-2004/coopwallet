using CoopWallet.Domain.Entities;
using CoopWallet.Domain.Enums;

namespace CoopWallet.Application.Abstractions;

// Interfaces de repositorio (patrón Repositorio). La capa Infrastructure las implementa con EF Core.

public interface IUsuarioRepository
{
    Task<Usuario?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Usuario?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<Usuario?> GetBySocioIdAsync(Guid socioId, CancellationToken ct = default);
    Task<bool> ExistsEmailAsync(string email, CancellationToken ct = default);
    Task AddAsync(Usuario usuario, CancellationToken ct = default);
}

public interface ISocioRepository
{
    Task<Socio?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Socio?> GetByNumeroAsync(string numeroSocio, CancellationToken ct = default);
    Task<bool> ExistsNumeroOIdentidadAsync(string numeroSocio, string identidad, CancellationToken ct = default);
    Task<(IReadOnlyList<Socio> Items, int Total)> SearchAsync(string? q, int page, int pageSize, CancellationToken ct = default);
    Task<string> NextNumeroSocioAsync(CancellationToken ct = default);
    Task AddAsync(Socio socio, CancellationToken ct = default);
}

public interface ICuentaRepository
{
    Task<Cuenta?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Cuenta?> GetByNumeroAsync(string numero, CancellationToken ct = default);
    Task<IReadOnlyList<Cuenta>> GetBySocioAsync(Guid socioId, CancellationToken ct = default);
    Task<string> NextNumeroCuentaAsync(TipoCuenta tipo, CancellationToken ct = default);
    Task AddAsync(Cuenta cuenta, CancellationToken ct = default);
}

public interface IMovimientoRepository
{
    Task<(IReadOnlyList<Movimiento> Items, int Total)> GetByCuentaAsync(Guid cuentaId, DateTime? desde, DateTime? hasta, int page, int pageSize, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<Movimiento> movimientos, CancellationToken ct = default);
}

public interface ITransferenciaRepository
{
    Task<Transferencia?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Transferencia?> GetByIdempotencyKeyAsync(Guid usuarioId, string key, CancellationToken ct = default);
    /// <summary>Suma de lo transferido desde las cuentas del socio en el rango [desde, hasta).</summary>
    Task<decimal> SumMontoBySocioAsync(Guid socioId, DateTime desde, DateTime hasta, CancellationToken ct = default);
    Task<(IReadOnlyList<Transferencia> Items, int Total, decimal MontoTotal)> SearchAsync(DateTime? desde, DateTime? hasta, string? numeroSocio, int page, int pageSize, CancellationToken ct = default);
    Task AddAsync(Transferencia t, CancellationToken ct = default);
}

public interface IOtpRepository
{
    Task<CodigoOtp?> GetUltimoActivoAsync(Guid usuarioId, PropositoOtp proposito, CancellationToken ct = default);
    Task InvalidarAnterioresAsync(Guid usuarioId, PropositoOtp proposito, CancellationToken ct = default);
    Task AddAsync(CodigoOtp otp, CancellationToken ct = default);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);
    Task RevokeAllForUserAsync(Guid usuarioId, DateTime ahora, CancellationToken ct = default);
    Task AddAsync(RefreshToken token, CancellationToken ct = default);
}

public interface ISolicitudPrestamoRepository
{
    Task<SolicitudPrestamo?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<(IReadOnlyList<SolicitudPrestamo> Items, int Total)> SearchAsync(Guid? socioId, EstadoSolicitud? estado, int page, int pageSize, CancellationToken ct = default);
    Task<int> CountPendientesBySocioAsync(Guid socioId, CancellationToken ct = default);
    Task AddAsync(SolicitudPrestamo s, CancellationToken ct = default);
}

/// <summary>Unidad de trabajo: confirma los cambios y abre transacciones de base de datos.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task<ITransaction> BeginTransactionAsync(CancellationToken ct = default);
}

public interface ITransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct = default);
    Task RollbackAsync(CancellationToken ct = default);
}
