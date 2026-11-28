using System.Security.Cryptography;
using System.Text;
using CoopWallet.Application.Abstractions;
using CoopWallet.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CoopWallet.Infrastructure.Security;

public class JwtOptions
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "CoopWallet.Api";
    public string Audience { get; set; } = "CoopWallet.Mobile";
    /// <summary>Clave HMAC-SHA256 (mínimo 32 caracteres). Se toma de la variable de entorno Jwt__Key.</summary>
    public string Key { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}

public class BCryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 11;
    public string Hash(string value) => BCrypt.Net.BCrypt.HashPassword(value, WorkFactor);
    public bool Verify(string value, string hash)
    {
        try { return BCrypt.Net.BCrypt.Verify(value, hash); }
        catch (BCrypt.Net.SaltParseException) { return false; }
    }
}

public class JwtTokenService(IOptions<JwtOptions> options) : ITokenService
{
    private readonly JwtOptions _o = options.Value;

    public TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(_o.RefreshTokenDays);

    public (string Token, DateTime ExpiraEn) CreateAccessToken(Usuario usuario)
    {
        var expira = DateTime.UtcNow.AddMinutes(_o.AccessTokenMinutes);
        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = usuario.Id.ToString(),
            [JwtRegisteredClaimNames.Email] = usuario.Email,
            [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
            ["role"] = usuario.Rol.ToString(),
        };
        if (usuario.SocioId.HasValue) claims["socio_id"] = usuario.SocioId.Value.ToString();

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _o.Issuer,
            Audience = _o.Audience,
            Expires = expira,
            NotBefore = DateTime.UtcNow,
            Claims = claims,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_o.Key)), SecurityAlgorithms.HmacSha256)
        };
        return (new JsonWebTokenHandler().CreateToken(descriptor), expira);
    }

    public (string Token, string Hash) CreateRefreshToken()
    {
        var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));
        return (token, HashRefreshToken(token));
    }

    public string HashRefreshToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

public class RandomOtpGenerator : IOtpGenerator
{
    public string Generate() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
}

public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
