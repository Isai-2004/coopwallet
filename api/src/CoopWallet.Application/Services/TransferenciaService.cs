using CoopWallet.Application.Abstractions;
using CoopWallet.Application.Common;
using CoopWallet.Application.DTOs;
using CoopWallet.Domain.Entities;
using CoopWallet.Domain.Enums;
using CoopWallet.Domain.Exceptions;

namespace CoopWallet.Application.Services;

/// <summary>
/// Transferencias entre socios: validación de OTP, saldo, límite diario (L 10,000), idempotencia
/// y débito/crédito atómicos dentro de una transacción de base de datos.
/// </summary>
public class TransferenciaService(
    ICuentaRepository cuentas,
    ITransferenciaRepository transferencias,
    IMovimientoRepository movimientos,
    IUsuarioRepository usuarios,
    ISocioRepository socios,
    OtpService otp,
    IPushNotificationService push,
    IUnitOfWork uow,
    IClock clock)
{
    public async Task<OtpEnviadoDto> SolicitarOtpAsync(UserContext user, CancellationToken ct = default)
    {
        RequiereSocio(user);
        var usuario = await usuarios.GetByIdAsync(user.UsuarioId, ct) ?? throw new NotFoundException("Usuario no encontrado.");
        var expira = await otp.EmitirAsync(usuario, PropositoOtp.Transferencia, ct);
        await uow.SaveChangesAsync(ct);
        return new OtpEnviadoDto("Código enviado a su correo.", expira, Mapping.EnmascararEmail(usuario.Email));
    }

    public async Task<LimiteDiarioDto> GetLimiteDiarioAsync(UserContext user, CancellationToken ct = default)
    {
        RequiereSocio(user);
        var (desde, hasta) = HoraLocal.DiaLocal(clock.UtcNow);
        var usado = await transferencias.SumMontoBySocioAsync(user.SocioId!.Value, desde, hasta, ct);
        return new LimiteDiarioDto(Transferencia.LimiteDiario, usado, Math.Max(0, Transferencia.LimiteDiario - usado));
    }

    public async Task<DestinatarioDto> BuscarDestinatarioAsync(UserContext user, string numeroCuenta, CancellationToken ct = default)
    {
        RequiereSocio(user);
        var cuenta = await cuentas.GetByNumeroAsync(numeroCuenta.Trim(), ct);
        if (cuenta is null || cuenta.Tipo != TipoCuenta.AhorroVista)
            throw new NotFoundException("No existe una cuenta de ahorro con ese número.");
        var socio = await socios.GetByIdAsync(cuenta.SocioId, ct);
        return new DestinatarioDto(cuenta.Numero, EnmascararNombre(socio?.NombreCompleto ?? ""));
    }

    /// <returns>La transferencia y un indicador de si fue creada ahora (false = respuesta idempotente repetida).</returns>
    public async Task<(TransferenciaDto Dto, bool Creada)> TransferirAsync(
        UserContext user, CrearTransferenciaRequest req, string idempotencyKey, CancellationToken ct = default)
    {
        RequiereSocio(user);
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 100)
            throw new DomainException("El encabezado Idempotency-Key es obligatorio (máx. 100 caracteres).");

        // 1) Idempotencia: si ya se procesó esta clave, se devuelve el mismo resultado sin volver a debitar.
        var previa = await transferencias.GetByIdempotencyKeyAsync(user.UsuarioId, idempotencyKey, ct);
        if (previa is not null) return (await ToDtoAsync(previa, ct), false);

        // 2) Reglas sobre las cuentas
        var origen = await cuentas.GetByIdAsync(req.CuentaOrigenId, ct) ?? throw new NotFoundException("Cuenta de origen no encontrada.");
        if (origen.SocioId != user.SocioId) throw new ForbiddenException("La cuenta de origen no le pertenece.");
        if (!origen.PermiteTransferirDesde) throw new DomainException("Solo puede transferir desde su cuenta de ahorro a la vista.");

        var destino = await cuentas.GetByNumeroAsync(req.NumeroCuentaDestino.Trim(), ct)
                      ?? throw new NotFoundException("La cuenta destino no existe.");
        if (destino.Id == origen.Id) throw new DomainException("La cuenta destino debe ser distinta a la de origen.");
        if (destino.Tipo != TipoCuenta.AhorroVista) throw new DomainException("Solo se puede transferir a cuentas de ahorro a la vista.");

        var socioOrigen = await socios.GetByIdAsync(origen.SocioId, ct);
        var socioDestino = await socios.GetByIdAsync(destino.SocioId, ct);
        if (socioOrigen?.Bloqueado == true) throw new AccountLockedException("Su cuenta está bloqueada.");
        if (socioDestino?.Bloqueado == true) throw new DomainException("La cuenta destino no puede recibir fondos.");

        if (req.Monto <= 0) throw new DomainException("El monto debe ser mayor que cero.");
        if (origen.Saldo < req.Monto) throw new DomainException("Saldo insuficiente.");

        var ahora = clock.UtcNow;
        var (desde, hasta) = HoraLocal.DiaLocal(ahora);
        var usado = await transferencias.SumMontoBySocioAsync(origen.SocioId, desde, hasta, ct);
        if (usado + req.Monto > Transferencia.LimiteDiario)
            throw new DomainException($"Supera el límite diario de L {Transferencia.LimiteDiario:N2}. Disponible hoy: L {Math.Max(0, Transferencia.LimiteDiario - usado):N2}.");

        // 3) Segundo factor
        if (!await otp.ValidarAsync(user.UsuarioId, PropositoOtp.Transferencia, req.CodigoOtp, ct))
        {
            await uow.SaveChangesAsync(ct); // persiste el intento fallido del OTP
            throw new DomainException("Código OTP inválido o vencido.");
        }

        // 4) Débito y crédito atómicos
        var transferencia = new Transferencia
        {
            Referencia = $"TRF-{ahora:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            CuentaOrigenId = origen.Id,
            CuentaDestinoId = destino.Id,
            Monto = req.Monto,
            Descripcion = req.Descripcion?.Trim(),
            Fecha = ahora,
            UsuarioId = user.UsuarioId,
            IdempotencyKey = idempotencyKey
        };

        await using (var tx = await uow.BeginTransactionAsync(ct))
        {
            try
            {
                var debito = origen.Debitar(req.Monto, $"Transferencia enviada a {destino.Numero}", ahora, transferencia.Id);
                var credito = destino.Acreditar(req.Monto, $"Transferencia recibida de {origen.Numero}", ahora, transferencia.Id);
                await transferencias.AddAsync(transferencia, ct);
                await movimientos.AddRangeAsync([debito, credito], ct);
                await uow.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }
        }

        // 5) Notificaciones push (no afectan el resultado si fallan)
        await NotificarAsync(origen.SocioId, "Transferencia enviada", $"Enviaste L {req.Monto:N2} a la cuenta {destino.Numero}.", transferencia, ct);
        await NotificarAsync(destino.SocioId, "Transferencia recibida", $"Recibiste L {req.Monto:N2} de {socioOrigen?.NombreCompleto}.", transferencia, ct);

        return (Build(transferencia, origen, socioOrigen, destino, socioDestino), true);
    }

    public async Task<TransferenciaDto> GetAsync(UserContext user, Guid id, CancellationToken ct = default)
    {
        var t = await transferencias.GetByIdAsync(id, ct) ?? throw new NotFoundException("Transferencia no encontrada.");
        var origen = await cuentas.GetByIdAsync(t.CuentaOrigenId, ct);
        var destino = await cuentas.GetByIdAsync(t.CuentaDestinoId, ct);
        if (!user.EsAdmin && origen?.SocioId != user.SocioId && destino?.SocioId != user.SocioId)
            throw new ForbiddenException("La transferencia no pertenece al usuario autenticado.");
        return await ToDtoAsync(t, ct);
    }

    private async Task NotificarAsync(Guid socioId, string titulo, string cuerpo, Transferencia t, CancellationToken ct)
    {
        try
        {
            var usuario = await usuarios.GetBySocioIdAsync(socioId, ct);
            if (usuario?.FcmToken is null) return;
            await push.SendAsync(usuario.FcmToken, titulo, cuerpo,
                new Dictionary<string, string> { ["tipo"] = "transferencia", ["transferenciaId"] = t.Id.ToString() }, ct);
        }
        catch { /* la notificación es de mejor esfuerzo */ }
    }

    private async Task<TransferenciaDto> ToDtoAsync(Transferencia t, CancellationToken ct)
    {
        var origen = await cuentas.GetByIdAsync(t.CuentaOrigenId, ct);
        var destino = await cuentas.GetByIdAsync(t.CuentaDestinoId, ct);
        var so = origen is null ? null : await socios.GetByIdAsync(origen.SocioId, ct);
        var sd = destino is null ? null : await socios.GetByIdAsync(destino.SocioId, ct);
        return Build(t, origen, so, destino, sd);
    }

    private static TransferenciaDto Build(Transferencia t, Cuenta? o, Socio? so, Cuenta? d, Socio? sd) =>
        new(t.Id, t.Referencia, t.Fecha, t.Monto, t.Descripcion,
            o?.Numero ?? "", so?.NombreCompleto ?? "", d?.Numero ?? "", EnmascararNombre(sd?.NombreCompleto ?? ""),
            o?.Saldo ?? 0);

    /// <summary>"María José López" → "María J. L." para no exponer el nombre completo del destinatario.</summary>
    private static string EnmascararNombre(string nombre)
    {
        var partes = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length == 0) return "";
        return string.Join(' ', partes.Select((p, i) => i == 0 ? p : p[0] + "."));
    }

    private static void RequiereSocio(UserContext user)
    {
        if (!user.EsSocio || user.SocioId is null) throw new ForbiddenException("Solo los socios pueden realizar transferencias.");
    }
}
