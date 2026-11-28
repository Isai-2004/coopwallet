using CoopWallet.Api.Common;
using CoopWallet.Application.DTOs;
using CoopWallet.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CoopWallet.Api.Controllers;

/// <summary>Registro, verificación de correo, login, refresh rotativo, recuperación de contraseña y logout.</summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController(AuthService auth) : ControllerBase
{
    /// <summary>Registra un usuario vinculado a un socio existente y envía un código de verificación al correo.</summary>
    [HttpPost("register")]
    [ProducesResponseType<ApiResponse<OtpEnviadoDto>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Register(RegisterRequest req, CancellationToken ct) =>
        StatusCode(201, ApiResponse<OtpEnviadoDto>.Ok(await auth.RegisterAsync(req, ct)));

    /// <summary>Confirma el correo con el código de 6 dígitos e inicia sesión.</summary>
    [HttpPost("verify-email")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> VerifyEmail(VerifyEmailRequest req, CancellationToken ct) =>
        ApiResponse<AuthResponse>.Ok(await auth.VerifyEmailAsync(req, ct), "Correo verificado.");

    [HttpPost("resend-code")]
    [EnableRateLimiting("sensitive")]
    public async Task<ActionResult<ApiResponse<OtpEnviadoDto>>> Resend(ResendCodeRequest req, CancellationToken ct) =>
        ApiResponse<OtpEnviadoDto>.Ok(await auth.ResendVerificationAsync(req, ct));

    /// <summary>Inicia sesión. Limitado a 10 solicitudes por minuto por IP; bloquea 15 min tras 5 contraseñas incorrectas.</summary>
    [HttpPost("login")]
    [EnableRateLimiting("login")]
    [ProducesResponseType<ApiResponse<AuthResponse>>(200)]
    [ProducesResponseType<ApiResponse<object>>(401)]
    [ProducesResponseType<ApiResponse<object>>(423)]
    [ProducesResponseType(429)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login(LoginRequest req, CancellationToken ct) =>
        ApiResponse<AuthResponse>.Ok(await auth.LoginAsync(req, ct));

    /// <summary>Canjea un refresh token por un nuevo par de tokens (el refresh anterior queda revocado).</summary>
    [HttpPost("refresh")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Refresh(RefreshRequest req, CancellationToken ct) =>
        ApiResponse<AuthResponse>.Ok(await auth.RefreshAsync(req, ct));

    /// <summary>Envía una clave temporal al correo para restablecer la contraseña.</summary>
    [HttpPost("forgot-password")]
    [EnableRateLimiting("sensitive")]
    public async Task<ActionResult<ApiResponse<OtpEnviadoDto>>> Forgot(ForgotPasswordRequest req, CancellationToken ct) =>
        ApiResponse<OtpEnviadoDto>.Ok(await auth.ForgotPasswordAsync(req, ct));

    /// <summary>Restablece la contraseña con la clave temporal; también levanta el bloqueo por intentos fallidos.</summary>
    [HttpPost("reset-password")]
    public async Task<ActionResult<ApiResponse<object>>> Reset(ResetPasswordRequest req, CancellationToken ct)
    {
        await auth.ResetPasswordAsync(req, ct);
        return ApiResponse.Ok("Contraseña actualizada. Inicie sesión con su nueva contraseña.");
    }

    /// <summary>Cierra la sesión revocando el refresh token en el servidor.</summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<ActionResult<ApiResponse<object>>> Logout(LogoutRequest req, CancellationToken ct)
    {
        await auth.LogoutAsync(User.ToUserContext().UsuarioId, req, ct);
        return ApiResponse.Ok("Sesión cerrada.");
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<UsuarioDto>>> Me(CancellationToken ct) =>
        ApiResponse<UsuarioDto>.Ok(await auth.MeAsync(User.ToUserContext().UsuarioId, ct));

    /// <summary>Registra el token FCM del dispositivo para recibir notificaciones push.</summary>
    [Authorize]
    [HttpPut("device-token")]
    public async Task<ActionResult<ApiResponse<object>>> DeviceToken(DeviceTokenRequest req, CancellationToken ct)
    {
        await auth.RegistrarDispositivoAsync(User.ToUserContext().UsuarioId, req, ct);
        return ApiResponse.Ok("Dispositivo registrado.");
    }
}
