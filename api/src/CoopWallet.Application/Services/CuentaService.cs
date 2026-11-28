using CoopWallet.Application.Abstractions;
using CoopWallet.Application.Common;
using CoopWallet.Application.DTOs;
using CoopWallet.Domain.Entities;
using CoopWallet.Domain.Exceptions;

namespace CoopWallet.Application.Services;

/// <summary>Consulta de cuentas y movimientos. Un socio solo puede ver sus propias cuentas.</summary>
public class CuentaService(ICuentaRepository cuentas, IMovimientoRepository movimientos)
{
    public async Task<IReadOnlyList<CuentaDto>> GetMisCuentasAsync(UserContext user, CancellationToken ct = default)
    {
        if (!user.EsSocio || user.SocioId is null) throw new ForbiddenException("Solo los socios tienen cuentas.");
        var lista = await cuentas.GetBySocioAsync(user.SocioId.Value, ct);
        return lista.Select(c => c.ToDto()).ToList();
    }

    public async Task<PagedResult<MovimientoDto>> GetMovimientosAsync(
        UserContext user, Guid cuentaId, DateTime? desde, DateTime? hasta, int page, int pageSize, CancellationToken ct = default)
    {
        var cuenta = await ObtenerCuentaAutorizadaAsync(user, cuentaId, ct);
        if (desde.HasValue && hasta.HasValue && desde > hasta)
            throw new DomainException("La fecha 'desde' no puede ser mayor que 'hasta'.");
        (page, pageSize) = Paging.Normalize(page, pageSize);
        // 'hasta' es inclusivo: se toma hasta el final de ese día.
        var hastaExcl = hasta?.Date.AddDays(1);
        var (items, total) = await movimientos.GetByCuentaAsync(cuenta.Id, desde?.Date, hastaExcl, page, pageSize, ct);
        return new PagedResult<MovimientoDto>(items.Select(m => m.ToDto()).ToList(), page, pageSize, total);
    }

    /// <summary>Regla de autorización: el socio solo accede a sus cuentas; Admin puede consultar cualquiera.</summary>
    public async Task<Cuenta> ObtenerCuentaAutorizadaAsync(UserContext user, Guid cuentaId, CancellationToken ct = default)
    {
        var cuenta = await cuentas.GetByIdAsync(cuentaId, ct) ?? throw new NotFoundException("Cuenta no encontrada.");
        if (user.EsAdmin) return cuenta;
        if (!user.EsSocio || cuenta.SocioId != user.SocioId)
            throw new ForbiddenException("La cuenta no pertenece al usuario autenticado.");
        return cuenta;
    }
}
