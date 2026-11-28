using CoopWallet.Application.Common;
using CoopWallet.Application.DTOs;
using CoopWallet.Domain.Entities;
using CoopWallet.Domain.Enums;
using CoopWallet.Domain.Exceptions;
using Moq;

namespace CoopWallet.Tests.Application;

public class TransferenciaServiceTests
{
    private readonly Fixtures f = new();
    private readonly Guid usuarioId = Guid.NewGuid();
    private readonly Socio socioA = new() { NombreCompleto = "María López" };
    private readonly Socio socioB = new() { NombreCompleto = "Carlos Mejía" };
    private readonly Cuenta origen;
    private readonly Cuenta destino;
    private UserContext User => new(usuarioId, Rol.Socio, socioA.Id);

    public TransferenciaServiceTests()
    {
        origen = new Cuenta(5_000m) { Numero = "1000010001", Tipo = TipoCuenta.AhorroVista, SocioId = socioA.Id };
        destino = new Cuenta(100m) { Numero = "1000010002", Tipo = TipoCuenta.AhorroVista, SocioId = socioB.Id };
        f.Cuentas.Setup(c => c.GetByIdAsync(origen.Id, default)).ReturnsAsync(origen);
        f.Cuentas.Setup(c => c.GetByIdAsync(destino.Id, default)).ReturnsAsync(destino);
        f.Cuentas.Setup(c => c.GetByNumeroAsync(destino.Numero, default)).ReturnsAsync(destino);
        f.Socios.Setup(s => s.GetByIdAsync(socioA.Id, default)).ReturnsAsync(socioA);
        f.Socios.Setup(s => s.GetByIdAsync(socioB.Id, default)).ReturnsAsync(socioB);
        f.OtpValido(usuarioId);
    }

    private CrearTransferenciaRequest Req(decimal monto, string otp = "123456") => new(origen.Id, destino.Numero, monto, "Pago", otp);

    [Fact]
    public async Task Transferir_Valida_DebitaYAcreditaDentroDeTransaccion()
    {
        var (dto, creada) = await f.Transferencia().TransferirAsync(User, Req(1_200m), "key-1");

        Assert.True(creada);
        Assert.Equal(3_800m, origen.Saldo);
        Assert.Equal(1_300m, destino.Saldo);
        Assert.Equal(3_800m, dto.SaldoDisponible);
        f.Tx.Verify(t => t.CommitAsync(default), Times.Once);
        f.Movimientos.Verify(m => m.AddRangeAsync(It.Is<IEnumerable<Movimiento>>(l => l.Count() == 2), default), Times.Once);
    }

    [Fact]
    public async Task Transferir_SuperaLimiteDiario_Rechaza()
    {
        f.Transferencias.Setup(t => t.SumMontoBySocioAsync(socioA.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>(), default)).ReturnsAsync(9_500m);

        var ex = await Assert.ThrowsAsync<DomainException>(() => f.Transferencia().TransferirAsync(User, Req(600m), "key-2"));
        Assert.Contains("límite diario", ex.Message);
        Assert.Equal(5_000m, origen.Saldo);
    }

    [Fact]
    public async Task Transferir_SaldoInsuficiente_Rechaza()
    {
        await Assert.ThrowsAsync<DomainException>(() => f.Transferencia().TransferirAsync(User, Req(5_000.01m), "key-3"));
        f.Tx.Verify(t => t.CommitAsync(default), Times.Never);
    }

    [Fact]
    public async Task Transferir_OtpIncorrecto_RechazaYNoMueveSaldo()
    {
        await Assert.ThrowsAsync<DomainException>(() => f.Transferencia().TransferirAsync(User, Req(100m, "000000"), "key-4"));
        Assert.Equal(5_000m, origen.Saldo);
        f.Transferencias.Verify(t => t.AddAsync(It.IsAny<Transferencia>(), default), Times.Never);
    }

    [Fact]
    public async Task Transferir_MismaIdempotencyKey_NoDebitaDosVeces()
    {
        var previa = new Transferencia { CuentaOrigenId = origen.Id, CuentaDestinoId = destino.Id, Monto = 100m, IdempotencyKey = "key-5" };
        f.Transferencias.Setup(t => t.GetByIdempotencyKeyAsync(usuarioId, "key-5", default)).ReturnsAsync(previa);

        var (dto, creada) = await f.Transferencia().TransferirAsync(User, Req(100m), "key-5");

        Assert.False(creada);
        Assert.Equal(previa.Id, dto.Id);
        Assert.Equal(5_000m, origen.Saldo);
    }

    /// <summary>Prueba de autorización: un socio no puede transferir desde una cuenta ajena.</summary>
    [Fact]
    public async Task Transferir_DesdeCuentaAjena_LanzaForbidden()
    {
        var intruso = new UserContext(Guid.NewGuid(), Rol.Socio, Guid.NewGuid());
        f.OtpValido(intruso.UsuarioId);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Transferencia().TransferirAsync(intruso, Req(100m), "key-6"));
        Assert.Equal(5_000m, origen.Saldo);
    }

    [Fact]
    public async Task Transferir_RolAdministrador_LanzaForbidden()
    {
        var admin = new UserContext(Guid.NewGuid(), Rol.Administrador, null);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Transferencia().TransferirAsync(admin, Req(100m), "key-7"));
    }
}
