using CoopWallet.Domain.Entities;

namespace CoopWallet.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(string value);
    bool Verify(string value, string hash);
}

public interface ITokenService
{
    /// <summary>Genera el access token JWT (15 min por defecto).</summary>
    (string Token, DateTime ExpiraEn) CreateAccessToken(Usuario usuario);
    /// <summary>Genera un refresh token aleatorio (texto plano) y su hash SHA-256.</summary>
    (string Token, string Hash) CreateRefreshToken();
    string HashRefreshToken(string token);
    TimeSpan RefreshTokenLifetime { get; }
}

public interface IOtpGenerator
{
    string Generate();
}

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default);
}

public interface IPushNotificationService
{
    Task SendAsync(string? deviceToken, string title, string body, IDictionary<string, string>? data = null, CancellationToken ct = default);
}

public interface IClock
{
    DateTime UtcNow { get; }
}
