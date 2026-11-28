using CoopWallet.Domain.Entities;
using CoopWallet.Domain.Enums;
using CoopWallet.Domain.Exceptions;
using CoopWallet.Domain.Services;

namespace CoopWallet.Tests.Domain;

public class CuentaTests
{
    [Fact]
    public void Debitar_ConSaldoSuficiente_RestaYGeneraMovimiento()
    {
        var c = new Cuenta(1000m) { Tipo = TipoCuenta.AhorroVista };
        var mov = c.Debitar(250m, "Prueba", DateTime.UtcNow);
        Assert.Equal(750m, c.Saldo);
        Assert.Equal(TipoMovimiento.Debito, mov.Tipo);
        Assert.Equal(750m, mov.SaldoResultante);
    }

    [Fact]
    public void Debitar_SinSaldo_LanzaDomainException()
    {
        var c = new Cuenta(100m);
        var ex = Assert.Throws<DomainException>(() => c.Debitar(100.01m, "x", DateTime.UtcNow));
        Assert.Contains("Saldo insuficiente", ex.Message);
        Assert.Equal(100m, c.Saldo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Acreditar_MontoNoPositivo_LanzaDomainException(decimal monto)
    {
        var c = new Cuenta(0);
        Assert.Throws<DomainException>(() => c.Acreditar(monto, "x", DateTime.UtcNow));
    }
}

public class UsuarioBloqueoTests
{
    [Fact]
    public void CincoIntentosFallidos_BloqueanLaCuenta15Minutos()
    {
        var ahora = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var u = new Usuario();
        for (var i = 0; i < 4; i++) u.RegistrarIntentoFallido(ahora);
        Assert.False(u.EstaBloqueadoTemporalmente(ahora));

        u.RegistrarIntentoFallido(ahora);
        Assert.True(u.EstaBloqueadoTemporalmente(ahora.AddMinutes(14)));
        Assert.False(u.EstaBloqueadoTemporalmente(ahora.AddMinutes(16)));
    }
}

public class CalculadoraPrestamoTests
{
    [Fact]
    public void CuotaMensual_Personal50000a24Meses_Es2496_21()
    {
        // P·i/(1-(1+i)^-n) con i = 0.18/12
        Assert.Equal(2496.21m, CalculadoraPrestamo.CuotaMensual(50_000m, 0.18m, 24));
    }

    [Fact]
    public void TablaAmortizacion_TerminaConSaldoCero()
    {
        var tabla = CalculadoraPrestamo.TablaAmortizacion(15_000m, 0.15m, 12);
        Assert.Equal(12, tabla.Count);
        Assert.Equal(0m, tabla[^1].SaldoPendiente);
        Assert.Equal(15_000m, tabla.Sum(c => c.Capital));
    }

    [Theory]
    [InlineData(TipoPrestamo.Personal, 37)]
    [InlineData(TipoPrestamo.Consumo, 25)]
    public void Validar_PlazoMayorAlPermitido_LanzaDomainException(TipoPrestamo tipo, int plazo)
    {
        Assert.Throws<DomainException>(() => CalculadoraPrestamo.Validar(tipo, 10_000m, plazo));
    }

    [Fact]
    public void Resolver_SolicitudYaResuelta_LanzaDomainException()
    {
        var s = new SolicitudPrestamo();
        s.Resolver(true, "Aprobado", Guid.NewGuid(), DateTime.UtcNow);
        Assert.Throws<DomainException>(() => s.Resolver(false, "Otra vez", Guid.NewGuid(), DateTime.UtcNow));
    }
}
