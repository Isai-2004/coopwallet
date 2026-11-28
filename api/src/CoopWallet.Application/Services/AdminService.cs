using CoopWallet.Application.Abstractions;
using CoopWallet.Application.Common;
using CoopWallet.Application.DTOs;
using CoopWallet.Domain.Entities;
using CoopWallet.Domain.Enums;
using CoopWallet.Domain.Exceptions;

namespace CoopWallet.Application.Services;

/// <summary>Gestión de socios, bloqueo / desbloqueo y reporte de transacciones (rol Administrador).</summary>
public class AdminService(
    ISocioRepository socios,
    ICuentaRepository cuentas,
    IMovimientoRepository movimientos,
    IUsuarioRepository usuarios,
    ITransferenciaRepository transferencias,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork uow,
    IClock clock)
{
    public async Task<PagedResult<SocioDto>> ListarSociosAsync(UserContext user, string? q, int page, int pageSize, CancellationToken ct = default)
    {
        RequiereAdmin(user);
        (page, pageSize) = Paging.Normalize(page, pageSize);
        var (items, total) = await socios.SearchAsync(q, page, pageSize, ct);
        return new PagedResult<SocioDto>(items.Select(s => s.ToDto(clock.UtcNow)).ToList(), page, pageSize, total);
    }

    public async Task<SocioDto> GetSocioAsync(UserContext user, Guid id, CancellationToken ct = default)
    {
        RequiereAdmin(user);
        var s = await socios.GetByIdAsync(id, ct) ?? throw new NotFoundException("Socio no encontrado.");
        return s.ToDto(clock.UtcNow);
    }

    /// <summary>Alta de socio en ventanilla: crea el socio con su cuenta de ahorro y de aportaciones.</summary>
    public async Task<SocioDto> CrearSocioAsync(UserContext user, CrearSocioRequest req, CancellationToken ct = default)
    {
        RequiereAdmin(user);
        var numero = await socios.NextNumeroSocioAsync(ct);
        if (await socios.ExistsNumeroOIdentidadAsync(numero, req.Identidad.Trim(), ct))
            throw new ConflictException("Ya existe un socio con esa identidad.");
        var ahora = clock.UtcNow;
        var socio = new Socio
        {
            NumeroSocio = numero,
            Identidad = req.Identidad.Trim(),
            NombreCompleto = req.NombreCompleto.Trim(),
            Telefono = req.Telefono?.Trim(),
            Direccion = req.Direccion?.Trim(),
            FechaIngreso = ahora
        };
        await socios.AddAsync(socio, ct);

        var nuevos = new List<Movimiento>();
        foreach (var (tipo, deposito) in new[] { (TipoCuenta.AhorroVista, req.DepositoInicialAhorro), (TipoCuenta.Aportaciones, req.DepositoInicialAportaciones) })
        {
            var c = new Cuenta { Numero = await cuentas.NextNumeroCuentaAsync(tipo, ct), Tipo = tipo, SocioId = socio.Id, AbiertaEn = ahora };
            if (deposito > 0) nuevos.Add(c.Acreditar(deposito, "Depósito inicial en ventanilla", ahora));
            socio.Cuentas.Add(c);
            await cuentas.AddAsync(c, ct);
        }
        await movimientos.AddRangeAsync(nuevos, ct);
        await uow.SaveChangesAsync(ct);
        return socio.ToDto(ahora);
    }

    public async Task<SocioDto> ActualizarSocioAsync(UserContext user, Guid id, ActualizarSocioRequest req, CancellationToken ct = default)
    {
        RequiereAdmin(user);
        var s = await socios.GetByIdAsync(id, ct) ?? throw new NotFoundException("Socio no encontrado.");
        s.NombreCompleto = req.NombreCompleto.Trim();
        s.Telefono = req.Telefono?.Trim();
        s.Direccion = req.Direccion?.Trim();
        await uow.SaveChangesAsync(ct);
        return s.ToDto(clock.UtcNow);
    }

    /// <summary>Bloquea (revoca sesiones) o desbloquea (también limpia el bloqueo por intentos fallidos).</summary>
    public async Task<SocioDto> CambiarBloqueoAsync(UserContext user, Guid id, BloqueoRequest req, CancellationToken ct = default)
    {
        RequiereAdmin(user);
        var s = await socios.GetByIdAsync(id, ct) ?? throw new NotFoundException("Socio no encontrado.");
        var u = await usuarios.GetBySocioIdAsync(s.Id, ct);
        if (req.Bloqueado)
        {
            if (string.IsNullOrWhiteSpace(req.Motivo)) throw new DomainException("Indique el motivo del bloqueo.");
            s.Bloqueado = true;
            s.MotivoBloqueo = req.Motivo.Trim();
            if (u is not null) await refreshTokens.RevokeAllForUserAsync(u.Id, clock.UtcNow, ct);
        }
        else
        {
            s.Bloqueado = false;
            s.MotivoBloqueo = null;
            u?.Desbloquear();
        }
        await uow.SaveChangesAsync(ct);
        return s.ToDto(clock.UtcNow);
    }

    public async Task<ReporteTransaccionesDto> ReporteTransaccionesAsync(
        UserContext user, DateTime? desde, DateTime? hasta, string? numeroSocio, int page, int pageSize, CancellationToken ct = default)
    {
        RequiereAdmin(user);
        (page, pageSize) = Paging.Normalize(page, pageSize);
        var (items, total, monto) = await transferencias.SearchAsync(desde?.Date, hasta?.Date.AddDays(1), numeroSocio, page, pageSize, ct);
        var dtos = items.Select(t => new TransaccionReporteDto(
            t.Id, t.Referencia, t.Fecha, t.Monto,
            t.CuentaOrigen?.Numero ?? "", t.CuentaOrigen?.Socio?.NombreCompleto ?? "",
            t.CuentaDestino?.Numero ?? "", t.CuentaDestino?.Socio?.NombreCompleto ?? "", t.Descripcion)).ToList();
        return new ReporteTransaccionesDto(new PagedResult<TransaccionReporteDto>(dtos, page, pageSize, total).ToDto(), monto, total);
    }

    private static void RequiereAdmin(UserContext user)
    {
        if (!user.EsAdmin) throw new ForbiddenException("Solo el Administrador puede acceder a este recurso.");
    }
}
