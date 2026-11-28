using CoopWallet.Application.Abstractions;
using CoopWallet.Application.Common;
using CoopWallet.Application.DTOs;
using CoopWallet.Domain.Entities;
using CoopWallet.Domain.Enums;
using CoopWallet.Domain.Exceptions;
using CoopWallet.Domain.Services;

namespace CoopWallet.Application.Services;

/// <summary>Simulador, solicitud y resolución de préstamos. Solo el Oficial de créditos puede aprobar o rechazar.</summary>
public class PrestamoService(
    ISolicitudPrestamoRepository solicitudes,
    ICuentaRepository cuentas,
    IMovimientoRepository movimientos,
    IUsuarioRepository usuarios,
    IPushNotificationService push,
    IUnitOfWork uow,
    IClock clock)
{
    public const int MaxSolicitudesPendientes = 2;

    public SimulacionDto Simular(SimularPrestamoRequest req)
    {
        var tipo = ParseTipo(req.Tipo);
        CalculadoraPrestamo.Validar(tipo, req.Monto, req.PlazoMeses);
        var (tasa, _) = CalculadoraPrestamo.Producto(tipo);
        var tabla = CalculadoraPrestamo.TablaAmortizacion(req.Monto, tasa, req.PlazoMeses);
        var cuota = CalculadoraPrestamo.CuotaMensual(req.Monto, tasa, req.PlazoMeses);
        var total = tabla.Sum(c => c.Cuota);
        return new SimulacionDto(tipo.ToString(), req.Monto, req.PlazoMeses, tasa, cuota, total, total - req.Monto,
            tabla.Select(c => new CuotaDto(c.Numero, c.Cuota, c.Capital, c.Interes, c.SaldoPendiente)).ToList());
    }

    public async Task<SolicitudDto> SolicitarAsync(UserContext user, CrearSolicitudRequest req, CancellationToken ct = default)
    {
        if (!user.EsSocio || user.SocioId is null) throw new ForbiddenException("Solo los socios pueden solicitar préstamos.");
        var tipo = ParseTipo(req.Tipo);
        CalculadoraPrestamo.Validar(tipo, req.Monto, req.PlazoMeses);
        if (await solicitudes.CountPendientesBySocioAsync(user.SocioId.Value, ct) >= MaxSolicitudesPendientes)
            throw new DomainException($"Ya tiene {MaxSolicitudesPendientes} solicitudes pendientes de resolución.");

        var (tasa, _) = CalculadoraPrestamo.Producto(tipo);
        var s = new SolicitudPrestamo
        {
            SocioId = user.SocioId.Value,
            Tipo = tipo,
            Monto = req.Monto,
            PlazoMeses = req.PlazoMeses,
            TasaAnual = tasa,
            CuotaMensual = CalculadoraPrestamo.CuotaMensual(req.Monto, tasa, req.PlazoMeses),
            Destino = req.Destino?.Trim(),
            FechaSolicitud = clock.UtcNow
        };
        await solicitudes.AddAsync(s, ct);
        await uow.SaveChangesAsync(ct);
        var guardada = await solicitudes.GetByIdAsync(s.Id, ct) ?? s;
        return guardada.ToDto();
    }

    /// <summary>Socio: solo sus solicitudes. Oficial / Admin: todas, filtrables por estado.</summary>
    public async Task<PagedResult<SolicitudDto>> ListarAsync(UserContext user, string? estado, int page, int pageSize, CancellationToken ct = default)
    {
        EstadoSolicitud? filtro = null;
        if (!string.IsNullOrWhiteSpace(estado))
        {
            if (!Enum.TryParse<EstadoSolicitud>(estado, true, out var e)) throw new DomainException("Estado no válido.");
            filtro = e;
        }
        Guid? socioId = user.EsSocio ? user.SocioId ?? throw new ForbiddenException() : null;
        (page, pageSize) = Paging.Normalize(page, pageSize);
        var (items, total) = await solicitudes.SearchAsync(socioId, filtro, page, pageSize, ct);
        return new PagedResult<SolicitudDto>(items.Select(s => s.ToDto()).ToList(), page, pageSize, total);
    }

    /// <summary>Aprueba o rechaza con comentario. Al aprobar, el monto se desembolsa en la cuenta de ahorro del socio.</summary>
    public async Task<SolicitudDto> ResolverAsync(UserContext user, Guid id, ResolverSolicitudRequest req, CancellationToken ct = default)
    {
        if (!user.EsOficial) throw new ForbiddenException("Solo el Oficial de créditos puede resolver solicitudes.");
        var s = await solicitudes.GetByIdAsync(id, ct) ?? throw new NotFoundException("Solicitud no encontrada.");
        var ahora = clock.UtcNow;

        await using (var tx = await uow.BeginTransactionAsync(ct))
        {
            try
            {
                s.Resolver(req.Aprobar, req.Comentario, user.UsuarioId, ahora);
                if (req.Aprobar)
                {
                    var ahorro = (await cuentas.GetBySocioAsync(s.SocioId, ct)).FirstOrDefault(c => c.Tipo == TipoCuenta.AhorroVista)
                                 ?? throw new DomainException("El socio no tiene cuenta de ahorro para el desembolso.");
                    var mov = ahorro.Acreditar(s.Monto, $"Desembolso préstamo {s.Tipo} ({s.PlazoMeses} meses)", ahora);
                    await movimientos.AddRangeAsync([mov], ct);
                }
                await uow.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }
        }

        try
        {
            var u = await usuarios.GetBySocioIdAsync(s.SocioId, ct);
            await push.SendAsync(u?.FcmToken, req.Aprobar ? "Préstamo aprobado" : "Préstamo rechazado",
                req.Aprobar ? $"Se acreditaron L {s.Monto:N2} en su cuenta de ahorro." : $"Comentario: {s.Comentario}",
                new Dictionary<string, string> { ["tipo"] = "prestamo", ["solicitudId"] = s.Id.ToString() }, ct);
        }
        catch { /* mejor esfuerzo */ }

        return s.ToDto();
    }

    private static TipoPrestamo ParseTipo(string tipo) =>
        Enum.TryParse<TipoPrestamo>(tipo, true, out var t) && Enum.IsDefined(t) ? t : throw new DomainException("Tipo de préstamo no válido (Personal o Consumo).");
}
