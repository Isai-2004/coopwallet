namespace CoopWallet.Application.DTOs;

public record RegisterRequest(string NumeroSocio, string Identidad, string Email, string Password);
public record VerifyEmailRequest(string Email, string Codigo);
public record ResendCodeRequest(string Email);
public record LoginRequest(string Email, string Password);
public record RefreshRequest(string RefreshToken);
public record LogoutRequest(string RefreshToken);
public record ForgotPasswordRequest(string Email);
public record ResetPasswordRequest(string Email, string Codigo, string NuevaPassword);
public record DeviceTokenRequest(string FcmToken);

public record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiraEn,
    string RefreshToken,
    DateTime RefreshTokenExpiraEn,
    UsuarioDto Usuario);

public record UsuarioDto(Guid Id, string Email, string Rol, Guid? SocioId, string? NumeroSocio, string? NombreCompleto);
