using CoopWallet.Application.Abstractions;
using CoopWallet.Application.DTOs;
using CoopWallet.Domain.Entities;
using CoopWallet.Domain.Enums;
using CoopWallet.Domain.Exceptions;

namespace CoopWallet.Application.Services;

/// <summary>Casos de uso de autenticación: registro, verificación, login, refresh rotativo, recuperación y logout.</summary>
public class AuthService(
    IUsuarioRepository usuarios,
    ISocioRepository socios,
    IRefreshTokenRepository refreshTokens,
    IPasswordHasher hasher,
    ITokenService tokens,
    OtpService otp,
    IUnitOfWork uow,
    IClock clock)
{
    private static string Normalizar(string email) => email.Trim().ToLowerInvariant();

    /// <summary>Registro: vincula el correo con un socio existente (número de socio + identidad) y envía código de verificación.</summary>
    public async Task<OtpEnviadoDto> RegisterAsync(RegisterRequest req, CancellationToken ct = default)
    {
        var email = Normalizar(req.Email);
        var socio = await socios.GetByNumeroAsync(req.NumeroSocio.Trim(), ct);
        if (socio is null || socio.Identidad != req.Identidad.Trim())
            throw new DomainException("El número de socio y la identidad no coinciden con nuestros registros.");
        if (socio.Bloqueado)
            throw new AccountLockedException("El socio se encuentra bloqueado. Comuníquese con la cooperativa.");

        var existente = await usuarios.GetBySocioIdAsync(socio.Id, ct);
        if (existente is not null && existente.EmailVerificado)
            throw new ConflictException("Este socio ya tiene un usuario registrado.");
        if (existente is null && await usuarios.ExistsEmailAsync(email, ct))
            throw new ConflictException("El correo ya está registrado.");

        var usuario = existente ?? new Usuario { SocioId = socio.Id, Rol = Rol.Socio, CreadoEn = clock.UtcNow };
        usuario.Email = email;
        usuario.PasswordHash = hasher.Hash(req.Password);
        usuario.EmailVerificado = false;
        if (existente is null) await usuarios.AddAsync(usuario, ct);

        var expira = await otp.EmitirAsync(usuario, PropositoOtp.VerificarEmail, ct);
        await uow.SaveChangesAsync(ct);
        return new OtpEnviadoDto("Te enviamos un código de verificación a tu correo.", expira, Mapping.EnmascararEmail(email));
    }

    public async Task<OtpEnviadoDto> ResendVerificationAsync(ResendCodeRequest req, CancellationToken ct = default)
    {
        var usuario = await usuarios.GetByEmailAsync(Normalizar(req.Email), ct);
        if (usuario is null || usuario.EmailVerificado)
            throw new DomainException("No hay una verificación pendiente para este correo.");
        var expira = await otp.EmitirAsync(usuario, PropositoOtp.VerificarEmail, ct);
        await uow.SaveChangesAsync(ct);
        return new OtpEnviadoDto("Código reenviado.", expira, Mapping.EnmascararEmail(usuario.Email));
    }

    public async Task<AuthResponse> VerifyEmailAsync(VerifyEmailRequest req, CancellationToken ct = default)
    {
        var usuario = await usuarios.GetByEmailAsync(Normalizar(req.Email), ct)
                      ?? throw new DomainException("Código inválido o vencido.");
        var ok = await otp.ValidarAsync(usuario.Id, PropositoOtp.VerificarEmail, req.Codigo, ct);
        if (!ok)
        {
            await uow.SaveChangesAsync(ct);
            throw new DomainException("Código inválido o vencido.");
        }
        usuario.EmailVerificado = true;
        return await EmitirSesionAsync(usuario, ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        var ahora = clock.UtcNow;
        var usuario = await usuarios.GetByEmailAsync(Normalizar(req.Email), ct);
        if (usuario is null)
            throw new UnauthorizedException("Correo o contraseña incorrectos.");

        if (usuario.EstaBloqueadoTemporalmente(ahora))
        {
            var minutos = Math.Ceiling((usuario.BloqueadoHasta!.Value - ahora).TotalMinutes);
            throw new AccountLockedException($"Cuenta bloqueada por intentos fallidos. Intente de nuevo en {minutos} minuto(s) o restablezca su contraseña.");
        }

        if (!hasher.Verify(req.Password, usuario.PasswordHash))
        {
            usuario.RegistrarIntentoFallido(ahora);
            await uow.SaveChangesAsync(ct);
            if (usuario.EstaBloqueadoTemporalmente(ahora))
                throw new AccountLockedException("Se superaron los 5 intentos permitidos. La cuenta quedó bloqueada por 15 minutos.");
            var restantes = Usuario.MaxIntentosFallidos - usuario.IntentosFallidos;
            throw new UnauthorizedException($"Correo o contraseña incorrectos. Le quedan {restantes} intento(s).");
        }

        if (usuario.Socio?.Bloqueado == true)
            throw new AccountLockedException("Su cuenta fue bloqueada por la cooperativa. Comuníquese con una agencia.");
        if (!usuario.EmailVerificado)
            throw new ForbiddenException("Debe verificar su correo antes de iniciar sesión.");

        usuario.RegistrarLoginExitoso();
        return await EmitirSesionAsync(usuario, ct);
    }

    /// <summary>Refresh rotativo: revoca el token usado y emite uno nuevo. Si se reutiliza un token revocado, revoca toda la sesión.</summary>
    public async Task<AuthResponse> RefreshAsync(RefreshRequest req, CancellationToken ct = default)
    {
        var ahora = clock.UtcNow;
        var hash = tokens.HashRefreshToken(req.RefreshToken);
        var stored = await refreshTokens.GetByHashAsync(hash, ct)
                     ?? throw new UnauthorizedException("Refresh token inválido.");

        if (stored.RevocadoEn is not null)
        {
            // Reutilización de un token ya rotado: posible robo. Se revocan todas las sesiones del usuario.
            await refreshTokens.RevokeAllForUserAsync(stored.UsuarioId, ahora, ct);
            await uow.SaveChangesAsync(ct);
            throw new UnauthorizedException("Refresh token reutilizado. Por seguridad se cerraron todas las sesiones.");
        }
        if (!stored.EstaActivo(ahora))
            throw new UnauthorizedException("Refresh token vencido.");

        var usuario = await usuarios.GetByIdAsync(stored.UsuarioId, ct)
                      ?? throw new UnauthorizedException("Usuario no encontrado.");
        if (usuario.Socio?.Bloqueado == true)
            throw new AccountLockedException("Su cuenta fue bloqueada por la cooperativa.");

        var respuesta = await EmitirSesionAsync(usuario, ct, save: false);
        stored.RevocadoEn = ahora;
        stored.ReemplazadoPorHash = tokens.HashRefreshToken(respuesta.RefreshToken);
        await uow.SaveChangesAsync(ct);
        return respuesta;
    }

    public async Task LogoutAsync(Guid usuarioId, LogoutRequest req, CancellationToken ct = default)
    {
        var stored = await refreshTokens.GetByHashAsync(tokens.HashRefreshToken(req.RefreshToken), ct);
        if (stored is not null && stored.UsuarioId == usuarioId && stored.RevocadoEn is null)
        {
            stored.RevocadoEn = clock.UtcNow;
            await uow.SaveChangesAsync(ct);
        }
    }

    /// <summary>Envía una clave temporal (OTP) al correo. Responde igual exista o no el correo, para no revelar usuarios.</summary>
    public async Task<OtpEnviadoDto> ForgotPasswordAsync(ForgotPasswordRequest req, CancellationToken ct = default)
    {
        var email = Normalizar(req.Email);
        var usuario = await usuarios.GetByEmailAsync(email, ct);
        var expira = clock.UtcNow.Add(OtpService.Vigencia);
        if (usuario is not null)
        {
            expira = await otp.EmitirAsync(usuario, PropositoOtp.RecuperarPassword, ct);
            await uow.SaveChangesAsync(ct);
        }
        return new OtpEnviadoDto("Si el correo está registrado, recibirá una clave temporal.", expira, Mapping.EnmascararEmail(email));
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest req, CancellationToken ct = default)
    {
        var usuario = await usuarios.GetByEmailAsync(Normalizar(req.Email), ct)
                      ?? throw new DomainException("Clave temporal inválida o vencida.");
        if (!await otp.ValidarAsync(usuario.Id, PropositoOtp.RecuperarPassword, req.Codigo, ct))
        {
            await uow.SaveChangesAsync(ct);
            throw new DomainException("Clave temporal inválida o vencida.");
        }
        usuario.PasswordHash = hasher.Hash(req.NuevaPassword);
        usuario.Desbloquear();
        usuario.EmailVerificado = true; // recibió el código en su correo
        await refreshTokens.RevokeAllForUserAsync(usuario.Id, clock.UtcNow, ct);
        await uow.SaveChangesAsync(ct);
    }

    public async Task<UsuarioDto> MeAsync(Guid usuarioId, CancellationToken ct = default)
    {
        var u = await usuarios.GetByIdAsync(usuarioId, ct) ?? throw new NotFoundException("Usuario no encontrado.");
        return u.ToDto();
    }

    public async Task RegistrarDispositivoAsync(Guid usuarioId, DeviceTokenRequest req, CancellationToken ct = default)
    {
        var u = await usuarios.GetByIdAsync(usuarioId, ct) ?? throw new NotFoundException("Usuario no encontrado.");
        u.FcmToken = req.FcmToken;
        await uow.SaveChangesAsync(ct);
    }

    private async Task<AuthResponse> EmitirSesionAsync(Usuario usuario, CancellationToken ct, bool save = true)
    {
        var ahora = clock.UtcNow;
        var (access, accessExp) = tokens.CreateAccessToken(usuario);
        var (refresh, refreshHash) = tokens.CreateRefreshToken();
        var rt = new RefreshToken
        {
            UsuarioId = usuario.Id,
            TokenHash = refreshHash,
            CreadoEn = ahora,
            ExpiraEn = ahora.Add(tokens.RefreshTokenLifetime)
        };
        await refreshTokens.AddAsync(rt, ct);
        if (save) await uow.SaveChangesAsync(ct);
        return new AuthResponse(access, accessExp, refresh, rt.ExpiraEn, usuario.ToDto());
    }
}
