using CoopWallet.Application.DTOs;
using CoopWallet.Domain.Entities;
using CoopWallet.Domain.Enums;
using CoopWallet.Domain.Exceptions;
using Moq;

namespace CoopWallet.Tests.Application;

public class AuthServiceTests
{
    private readonly Fixtures f = new();

    private Usuario UsuarioSocio() => new()
    {
        Email = "maria@coop.hn", PasswordHash = "H:Clave123", Rol = Rol.Socio, EmailVerificado = true,
        SocioId = Guid.NewGuid(), Socio = new Socio()
    };

    [Fact]
    public async Task Login_CredencialesCorrectas_DevuelveTokensYGuardaRefresh()
    {
        var u = UsuarioSocio();
        f.Usuarios.Setup(r => r.GetByEmailAsync("maria@coop.hn", default)).ReturnsAsync(u);

        var res = await f.Auth().LoginAsync(new LoginRequest("MARIA@coop.hn ", "Clave123"));

        Assert.Equal("access", res.AccessToken);
        Assert.Equal("refresh", res.RefreshToken);
        f.RefreshTokens.Verify(r => r.AddAsync(It.Is<RefreshToken>(t => t.TokenHash == "refresh-hash"), default), Times.Once);
    }

    [Fact]
    public async Task Login_QuintoIntentoFallido_BloqueaLaCuenta()
    {
        var u = UsuarioSocio();
        u.IntentosFallidos = 4;
        f.Usuarios.Setup(r => r.GetByEmailAsync(u.Email, default)).ReturnsAsync(u);

        await Assert.ThrowsAsync<AccountLockedException>(() => f.Auth().LoginAsync(new LoginRequest(u.Email, "incorrecta")));
        Assert.True(u.EstaBloqueadoTemporalmente(f.Ahora));
        f.Uow.Verify(x => x.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task Login_CuentaBloqueada_RechazaAunConClaveCorrecta()
    {
        var u = UsuarioSocio();
        u.BloqueadoHasta = f.Ahora.AddMinutes(10);
        f.Usuarios.Setup(r => r.GetByEmailAsync(u.Email, default)).ReturnsAsync(u);

        await Assert.ThrowsAsync<AccountLockedException>(() => f.Auth().LoginAsync(new LoginRequest(u.Email, "Clave123")));
        f.Tokens.Verify(t => t.CreateAccessToken(It.IsAny<Usuario>()), Times.Never);
    }

    [Fact]
    public async Task Login_CorreoNoVerificado_Prohibido()
    {
        var u = UsuarioSocio();
        u.EmailVerificado = false;
        f.Usuarios.Setup(r => r.GetByEmailAsync(u.Email, default)).ReturnsAsync(u);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Auth().LoginAsync(new LoginRequest(u.Email, "Clave123")));
    }

    [Fact]
    public async Task Refresh_TokenValido_RotaElToken()
    {
        var u = UsuarioSocio();
        var stored = new RefreshToken { UsuarioId = u.Id, TokenHash = "viejo-hash", ExpiraEn = f.Ahora.AddDays(1) };
        f.RefreshTokens.Setup(r => r.GetByHashAsync("viejo-hash", default)).ReturnsAsync(stored);
        f.Usuarios.Setup(r => r.GetByIdAsync(u.Id, default)).ReturnsAsync(u);

        var res = await f.Auth().RefreshAsync(new RefreshRequest("viejo"));

        Assert.Equal("refresh", res.RefreshToken);
        Assert.Equal(f.Ahora, stored.RevocadoEn);
        Assert.Equal("refresh-hash", stored.ReemplazadoPorHash);
    }

    [Fact]
    public async Task Refresh_TokenReutilizado_RevocaTodasLasSesiones()
    {
        var uid = Guid.NewGuid();
        var stored = new RefreshToken { UsuarioId = uid, TokenHash = "viejo-hash", ExpiraEn = f.Ahora.AddDays(1), RevocadoEn = f.Ahora.AddHours(-1) };
        f.RefreshTokens.Setup(r => r.GetByHashAsync("viejo-hash", default)).ReturnsAsync(stored);

        await Assert.ThrowsAsync<UnauthorizedException>(() => f.Auth().RefreshAsync(new RefreshRequest("viejo")));
        f.RefreshTokens.Verify(r => r.RevokeAllForUserAsync(uid, f.Ahora, default), Times.Once);
    }

    [Fact]
    public async Task Register_IdentidadNoCoincide_LanzaDomainException()
    {
        f.Socios.Setup(s => s.GetByNumeroAsync("S-01004", default)).ReturnsAsync(new Socio { NumeroSocio = "S-01004", Identidad = "0101199511223" });
        await Assert.ThrowsAsync<DomainException>(() =>
            f.Auth().RegisterAsync(new RegisterRequest("S-01004", "9999999999999", "jose@coop.hn", "Clave1234")));
        f.Usuarios.Verify(u => u.AddAsync(It.IsAny<Usuario>(), default), Times.Never);
    }

    [Fact]
    public async Task Register_DatosValidos_CreaUsuarioNoVerificadoYEnviaCodigo()
    {
        var socio = new Socio { NumeroSocio = "S-01004", Identidad = "0101199511223" };
        f.Socios.Setup(s => s.GetByNumeroAsync("S-01004", default)).ReturnsAsync(socio);
        f.OtpGen.Setup(g => g.Generate()).Returns("654321");

        var res = await f.Auth().RegisterAsync(new RegisterRequest("S-01004", "0101199511223", "Jose@Coop.hn", "Clave1234"));

        f.Usuarios.Verify(u => u.AddAsync(It.Is<Usuario>(x => x.Email == "jose@coop.hn" && !x.EmailVerificado && x.SocioId == socio.Id), default));
        f.Email.Verify(e => e.SendAsync("jose@coop.hn", It.IsAny<string>(), It.Is<string>(b => b.Contains("654321")), default));
        Assert.Equal("j**e@coop.hn", res.EmailEnmascarado);
    }
}
