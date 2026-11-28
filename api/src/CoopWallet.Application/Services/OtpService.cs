using CoopWallet.Application.Abstractions;
using CoopWallet.Domain.Entities;
using CoopWallet.Domain.Enums;

namespace CoopWallet.Application.Services;

/// <summary>Genera, envía y valida códigos OTP de 6 dígitos (verificación de correo, transferencias y recuperación).</summary>
public class OtpService(
    IOtpRepository otps, IPasswordHasher hasher, IOtpGenerator generator, IEmailSender email, IClock clock)
{
    public static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(5);

    public async Task<DateTime> EmitirAsync(Usuario usuario, PropositoOtp proposito, CancellationToken ct = default)
    {
        await otps.InvalidarAnterioresAsync(usuario.Id, proposito, ct);
        var codigo = generator.Generate();
        var otp = new CodigoOtp
        {
            UsuarioId = usuario.Id,
            Proposito = proposito,
            CodigoHash = hasher.Hash(codigo),
            CreadoEn = clock.UtcNow,
            ExpiraEn = clock.UtcNow.Add(Vigencia)
        };
        await otps.AddAsync(otp, ct);

        var (asunto, texto) = proposito switch
        {
            PropositoOtp.VerificarEmail => ("Verifica tu correo - CoopWallet", "Tu código de verificación es"),
            PropositoOtp.Transferencia => ("Código para confirmar transferencia - CoopWallet", "Tu código para confirmar la transferencia es"),
            _ => ("Clave temporal - CoopWallet", "Tu clave temporal para restablecer la contraseña es")
        };
        var html = $"""
            <div style="font-family:Arial,sans-serif">
              <h2 style="color:#0B6E4F">Cooperativa Mixta La Esperanza</h2>
              <p>{texto}:</p>
              <p style="font-size:28px;letter-spacing:6px;font-weight:bold">{codigo}</p>
              <p>Vence en {Vigencia.TotalMinutes:0} minutos. Si no solicitaste este código, ignora este mensaje.</p>
            </div>
            """;
        await email.SendAsync(usuario.Email, asunto, html, ct);
        return otp.ExpiraEn;
    }

    /// <summary>Valida el código. Marca el OTP como usado si es correcto o suma un intento si no lo es (máx. 3).</summary>
    public async Task<bool> ValidarAsync(Guid usuarioId, PropositoOtp proposito, string codigo, CancellationToken ct = default)
    {
        var otp = await otps.GetUltimoActivoAsync(usuarioId, proposito, ct);
        if (otp is null || !otp.EsUtilizable(clock.UtcNow)) return false;
        if (!hasher.Verify(codigo, otp.CodigoHash))
        {
            otp.Intentos++;
            return false;
        }
        otp.Usado = true;
        return true;
    }
}
