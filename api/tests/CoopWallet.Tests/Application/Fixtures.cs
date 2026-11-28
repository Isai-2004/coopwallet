using CoopWallet.Application.Abstractions;
using CoopWallet.Application.Services;
using CoopWallet.Domain.Entities;
using CoopWallet.Domain.Enums;
using Moq;

namespace CoopWallet.Tests.Application;

/// <summary>Dobles de prueba compartidos (mocks de repositorios y servicios externos).</summary>
public class Fixtures
{
    public readonly DateTime Ahora = new(2026, 11, 28, 18, 0, 0, DateTimeKind.Utc);
    public readonly Mock<IUsuarioRepository> Usuarios = new();
    public readonly Mock<ISocioRepository> Socios = new();
    public readonly Mock<ICuentaRepository> Cuentas = new();
    public readonly Mock<IMovimientoRepository> Movimientos = new();
    public readonly Mock<ITransferenciaRepository> Transferencias = new();
    public readonly Mock<IOtpRepository> Otps = new();
    public readonly Mock<IRefreshTokenRepository> RefreshTokens = new();
    public readonly Mock<ISolicitudPrestamoRepository> Solicitudes = new();
    public readonly Mock<IPasswordHasher> Hasher = new();
    public readonly Mock<ITokenService> Tokens = new();
    public readonly Mock<IOtpGenerator> OtpGen = new();
    public readonly Mock<IEmailSender> Email = new();
    public readonly Mock<IPushNotificationService> Push = new();
    public readonly Mock<IUnitOfWork> Uow = new();
    public readonly Mock<ITransaction> Tx = new();
    public readonly Mock<IClock> Clock = new();

    public Fixtures()
    {
        Clock.Setup(c => c.UtcNow).Returns(Ahora);
        Uow.Setup(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Tx.Object);
        // Hasher "transparente": hash(x) = "H:" + x
        Hasher.Setup(h => h.Hash(It.IsAny<string>())).Returns<string>(s => "H:" + s);
        Hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns<string, string>((v, h) => h == "H:" + v);
        Tokens.Setup(t => t.CreateAccessToken(It.IsAny<Usuario>())).Returns(("access", Ahora.AddMinutes(15)));
        Tokens.Setup(t => t.CreateRefreshToken()).Returns(("refresh", "refresh-hash"));
        Tokens.Setup(t => t.HashRefreshToken(It.IsAny<string>())).Returns<string>(s => s + "-hash");
        Tokens.Setup(t => t.RefreshTokenLifetime).Returns(TimeSpan.FromDays(7));
    }

    public OtpService Otp() => new(Otps.Object, Hasher.Object, OtpGen.Object, Email.Object, Clock.Object);

    public AuthService Auth() => new(Usuarios.Object, Socios.Object, RefreshTokens.Object, Hasher.Object, Tokens.Object, Otp(), Uow.Object, Clock.Object);

    public TransferenciaService Transferencia() => new(Cuentas.Object, Transferencias.Object, Movimientos.Object, Usuarios.Object,
        Socios.Object, Otp(), Push.Object, Uow.Object, Clock.Object);

    public PrestamoService Prestamo() => new(Solicitudes.Object, Cuentas.Object, Movimientos.Object, Usuarios.Object, Push.Object, Uow.Object, Clock.Object);

    public AdminService Admin() => new(Socios.Object, Cuentas.Object, Movimientos.Object, Usuarios.Object, Transferencias.Object, RefreshTokens.Object, Uow.Object, Clock.Object);

    public CuentaService Cuenta() => new(Cuentas.Object, Movimientos.Object);

    /// <summary>Configura un OTP de transferencia válido con código "123456".</summary>
    public void OtpValido(Guid usuarioId, PropositoOtp proposito = PropositoOtp.Transferencia) =>
        Otps.Setup(o => o.GetUltimoActivoAsync(usuarioId, proposito, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CodigoOtp { UsuarioId = usuarioId, Proposito = proposito, CodigoHash = "H:123456", ExpiraEn = Ahora.AddMinutes(3) });
}
