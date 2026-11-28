using CoopWallet.Application.Abstractions;
using CoopWallet.Domain.Entities;
using CoopWallet.Domain.Enums;
using CoopWallet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoopWallet.Infrastructure.Repositories;

public class UsuarioRepository(AppDbContext db) : IUsuarioRepository
{
    public Task<Usuario?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Usuarios.Include(u => u.Socio).FirstOrDefaultAsync(u => u.Id == id, ct);
    public Task<Usuario?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        db.Usuarios.Include(u => u.Socio).FirstOrDefaultAsync(u => u.Email == email, ct);
    public Task<Usuario?> GetBySocioIdAsync(Guid socioId, CancellationToken ct = default) =>
        db.Usuarios.Include(u => u.Socio).FirstOrDefaultAsync(u => u.SocioId == socioId, ct);
    public Task<bool> ExistsEmailAsync(string email, CancellationToken ct = default) =>
        db.Usuarios.AnyAsync(u => u.Email == email, ct);
    public async Task AddAsync(Usuario usuario, CancellationToken ct = default) => await db.Usuarios.AddAsync(usuario, ct);
}

public class SocioRepository(AppDbContext db) : ISocioRepository
{
    public Task<Socio?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Socios.Include(s => s.Cuentas).Include(s => s.Usuario).FirstOrDefaultAsync(s => s.Id == id, ct);
    public Task<Socio?> GetByNumeroAsync(string numeroSocio, CancellationToken ct = default) =>
        db.Socios.FirstOrDefaultAsync(s => s.NumeroSocio == numeroSocio, ct);
    public Task<bool> ExistsNumeroOIdentidadAsync(string numeroSocio, string identidad, CancellationToken ct = default) =>
        db.Socios.AnyAsync(s => s.NumeroSocio == numeroSocio || s.Identidad == identidad, ct);

    public async Task<(IReadOnlyList<Socio> Items, int Total)> SearchAsync(string? q, int page, int pageSize, CancellationToken ct = default)
    {
        var query = db.Socios.Include(s => s.Cuentas).Include(s => s.Usuario).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(s => s.NombreCompleto.Contains(q) || s.NumeroSocio.Contains(q) || s.Identidad.Contains(q)
                                     || (s.Usuario != null && s.Usuario.Email.Contains(q)));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(s => s.NumeroSocio).Skip((page - 1) * pageSize).Take(pageSize).AsSplitQuery().ToListAsync(ct);
        return (items, total);
    }

    public async Task<string> NextNumeroSocioAsync(CancellationToken ct = default)
    {
        var max = await db.Socios.Select(s => s.NumeroSocio).OrderByDescending(n => n).FirstOrDefaultAsync(ct);
        var n = max is not null && int.TryParse(max.Replace("S-", ""), out var v) ? v + 1 : 1001;
        return $"S-{n:D5}";
    }

    public async Task AddAsync(Socio socio, CancellationToken ct = default) => await db.Socios.AddAsync(socio, ct);
}

public class CuentaRepository(AppDbContext db) : ICuentaRepository
{
    public Task<Cuenta?> GetByIdAsync(Guid id, CancellationToken ct = default) => db.Cuentas.FirstOrDefaultAsync(c => c.Id == id, ct);
    public Task<Cuenta?> GetByNumeroAsync(string numero, CancellationToken ct = default) => db.Cuentas.FirstOrDefaultAsync(c => c.Numero == numero, ct);
    public async Task<IReadOnlyList<Cuenta>> GetBySocioAsync(Guid socioId, CancellationToken ct = default) =>
        await db.Cuentas.Where(c => c.SocioId == socioId).OrderBy(c => c.Tipo).ToListAsync(ct);

    public async Task<string> NextNumeroCuentaAsync(TipoCuenta tipo, CancellationToken ct = default)
    {
        var prefijo = tipo == TipoCuenta.AhorroVista ? "10" : "20";
        var nums = db.ChangeTracker.Entries<Cuenta>().Select(e => e.Entity.Numero)
            .Concat(await db.Cuentas.Select(c => c.Numero).ToListAsync(ct))
            .Where(n => n.StartsWith(prefijo)).Select(n => long.TryParse(n, out var v) ? v : 0);
        var max = nums.DefaultIfEmpty(long.Parse(prefijo + "00010000")).Max();
        return (max + 1).ToString();
    }

    public async Task AddAsync(Cuenta cuenta, CancellationToken ct = default) => await db.Cuentas.AddAsync(cuenta, ct);
}

public class MovimientoRepository(AppDbContext db) : IMovimientoRepository
{
    public async Task<(IReadOnlyList<Movimiento> Items, int Total)> GetByCuentaAsync(
        Guid cuentaId, DateTime? desde, DateTime? hasta, int page, int pageSize, CancellationToken ct = default)
    {
        var q = db.Movimientos.AsNoTracking().Where(m => m.CuentaId == cuentaId);
        if (desde.HasValue) q = q.Where(m => m.Fecha >= desde.Value);
        if (hasta.HasValue) q = q.Where(m => m.Fecha < hasta.Value);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(m => m.Fecha).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public async Task AddRangeAsync(IEnumerable<Movimiento> movimientos, CancellationToken ct = default)
    {
        foreach (var m in movimientos)
            if (db.Entry(m).State == EntityState.Detached) await db.Movimientos.AddAsync(m, ct);
    }
}

public class TransferenciaRepository(AppDbContext db) : ITransferenciaRepository
{
    public Task<Transferencia?> GetByIdAsync(Guid id, CancellationToken ct = default) => db.Transferencias.FirstOrDefaultAsync(t => t.Id == id, ct);
    public Task<Transferencia?> GetByIdempotencyKeyAsync(Guid usuarioId, string key, CancellationToken ct = default) =>
        db.Transferencias.FirstOrDefaultAsync(t => t.UsuarioId == usuarioId && t.IdempotencyKey == key, ct);

    public async Task<decimal> SumMontoBySocioAsync(Guid socioId, DateTime desde, DateTime hasta, CancellationToken ct = default)
    {
        var montos = await db.Transferencias
            .Where(t => t.CuentaOrigen!.SocioId == socioId && t.Fecha >= desde && t.Fecha < hasta)
            .Select(t => t.Monto).ToListAsync(ct);
        return montos.Sum();
    }

    public async Task<(IReadOnlyList<Transferencia> Items, int Total, decimal MontoTotal)> SearchAsync(
        DateTime? desde, DateTime? hasta, string? numeroSocio, int page, int pageSize, CancellationToken ct = default)
    {
        var q = db.Transferencias.AsNoTracking()
            .Include(t => t.CuentaOrigen).ThenInclude(c => c!.Socio)
            .Include(t => t.CuentaDestino).ThenInclude(c => c!.Socio)
            .AsQueryable();
        if (desde.HasValue) q = q.Where(t => t.Fecha >= desde.Value);
        if (hasta.HasValue) q = q.Where(t => t.Fecha < hasta.Value);
        if (!string.IsNullOrWhiteSpace(numeroSocio))
            q = q.Where(t => t.CuentaOrigen!.Socio!.NumeroSocio == numeroSocio || t.CuentaDestino!.Socio!.NumeroSocio == numeroSocio);
        var total = await q.CountAsync(ct);
        var monto = (await q.Select(t => t.Monto).ToListAsync(ct)).Sum();
        var items = await q.OrderByDescending(t => t.Fecha).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total, monto);
    }

    public async Task AddAsync(Transferencia t, CancellationToken ct = default) => await db.Transferencias.AddAsync(t, ct);
}

public class OtpRepository(AppDbContext db) : IOtpRepository
{
    public Task<CodigoOtp?> GetUltimoActivoAsync(Guid usuarioId, PropositoOtp proposito, CancellationToken ct = default) =>
        db.CodigosOtp.Where(o => o.UsuarioId == usuarioId && o.Proposito == proposito && !o.Usado)
            .OrderByDescending(o => o.CreadoEn).FirstOrDefaultAsync(ct);

    public async Task InvalidarAnterioresAsync(Guid usuarioId, PropositoOtp proposito, CancellationToken ct = default)
    {
        var activos = await db.CodigosOtp.Where(o => o.UsuarioId == usuarioId && o.Proposito == proposito && !o.Usado).ToListAsync(ct);
        foreach (var o in activos) o.Usado = true;
    }

    public async Task AddAsync(CodigoOtp otp, CancellationToken ct = default) => await db.CodigosOtp.AddAsync(otp, ct);
}

public class RefreshTokenRepository(AppDbContext db) : IRefreshTokenRepository
{
    public Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default) =>
        db.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == tokenHash, ct);

    public async Task RevokeAllForUserAsync(Guid usuarioId, DateTime ahora, CancellationToken ct = default)
    {
        var activos = await db.RefreshTokens.Where(r => r.UsuarioId == usuarioId && r.RevocadoEn == null).ToListAsync(ct);
        foreach (var r in activos) r.RevocadoEn = ahora;
    }

    public async Task AddAsync(RefreshToken token, CancellationToken ct = default) => await db.RefreshTokens.AddAsync(token, ct);
}

public class SolicitudPrestamoRepository(AppDbContext db) : ISolicitudPrestamoRepository
{
    public Task<SolicitudPrestamo?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.SolicitudesPrestamo.Include(s => s.Socio).FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<(IReadOnlyList<SolicitudPrestamo> Items, int Total)> SearchAsync(
        Guid? socioId, EstadoSolicitud? estado, int page, int pageSize, CancellationToken ct = default)
    {
        var q = db.SolicitudesPrestamo.AsNoTracking().Include(s => s.Socio).AsQueryable();
        if (socioId.HasValue) q = q.Where(s => s.SocioId == socioId.Value);
        if (estado.HasValue) q = q.Where(s => s.Estado == estado.Value);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(s => s.FechaSolicitud).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public Task<int> CountPendientesBySocioAsync(Guid socioId, CancellationToken ct = default) =>
        db.SolicitudesPrestamo.CountAsync(s => s.SocioId == socioId && s.Estado == EstadoSolicitud.Pendiente, ct);

    public async Task AddAsync(SolicitudPrestamo s, CancellationToken ct = default) => await db.SolicitudesPrestamo.AddAsync(s, ct);
}
