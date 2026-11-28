using CoopWallet.Application.Common;
using CoopWallet.Application.DTOs;
using CoopWallet.Domain.Entities;
using CoopWallet.Domain.Enums;
using CoopWallet.Domain.Exceptions;
using Moq;

namespace CoopWallet.Tests.Application;

public class PrestamoServiceTests
{
    private readonly Fixtures f = new();

    [Fact]
    public void Simular_Consumo_UsaTasa15()
    {
        var s = f.Prestamo().Simular(new SimularPrestamoRequest("consumo", 15_000m, 12));
        Assert.Equal(0.15m, s.TasaAnual);
        Assert.Equal(12, s.Tabla.Count);
        Assert.True(s.TotalIntereses > 0);
    }

    /// <summary>Prueba de autorización: un Socio no puede aprobar préstamos (403).</summary>
    [Fact]
    public async Task Resolver_ComoSocio_LanzaForbidden()
    {
        var socio = new UserContext(Guid.NewGuid(), Rol.Socio, Guid.NewGuid());
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            f.Prestamo().ResolverAsync(socio, Guid.NewGuid(), new ResolverSolicitudRequest(true, "ok")));
        f.Solicitudes.Verify(s => s.GetByIdAsync(It.IsAny<Guid>(), default), Times.Never);
    }

    [Fact]
    public async Task Resolver_AprobarComoOficial_DesembolsaEnAhorro()
    {
        var socioId = Guid.NewGuid();
        var sol = new SolicitudPrestamo { SocioId = socioId, Tipo = TipoPrestamo.Personal, Monto = 20_000m, PlazoMeses = 12 };
        var ahorro = new Cuenta(1_000m) { Tipo = TipoCuenta.AhorroVista, SocioId = socioId };
        f.Solicitudes.Setup(s => s.GetByIdAsync(sol.Id, default)).ReturnsAsync(sol);
        f.Cuentas.Setup(c => c.GetBySocioAsync(socioId, default)).ReturnsAsync([ahorro]);
        var oficial = new UserContext(Guid.NewGuid(), Rol.OficialCredito, null);

        var dto = await f.Prestamo().ResolverAsync(oficial, sol.Id, new ResolverSolicitudRequest(true, "Cumple requisitos"));

        Assert.Equal("Aprobada", dto.Estado);
        Assert.Equal(21_000m, ahorro.Saldo);
        Assert.Equal(oficial.UsuarioId, sol.OficialId);
        f.Tx.Verify(t => t.CommitAsync(default), Times.Once);
    }

    [Fact]
    public async Task Solicitar_ConDosPendientes_Rechaza()
    {
        var socio = new UserContext(Guid.NewGuid(), Rol.Socio, Guid.NewGuid());
        f.Solicitudes.Setup(s => s.CountPendientesBySocioAsync(socio.SocioId!.Value, default)).ReturnsAsync(2);
        await Assert.ThrowsAsync<DomainException>(() =>
            f.Prestamo().SolicitarAsync(socio, new CrearSolicitudRequest("Personal", 10_000m, 12, null)));
    }
}

public class AdminYCuentaTests
{
    private readonly Fixtures f = new();

    [Fact]
    public async Task Reporte_ComoOficial_LanzaForbidden()
    {
        var oficial = new UserContext(Guid.NewGuid(), Rol.OficialCredito, null);
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Admin().ReporteTransaccionesAsync(oficial, null, null, null, 1, 20));
    }

    [Fact]
    public async Task Bloquear_Socio_RevocaSesiones()
    {
        var socio = new Socio();
        var usuario = new Usuario { SocioId = socio.Id };
        f.Socios.Setup(s => s.GetByIdAsync(socio.Id, default)).ReturnsAsync(socio);
        f.Usuarios.Setup(u => u.GetBySocioIdAsync(socio.Id, default)).ReturnsAsync(usuario);
        var admin = new UserContext(Guid.NewGuid(), Rol.Administrador, null);

        var dto = await f.Admin().CambiarBloqueoAsync(admin, socio.Id, new BloqueoRequest(true, "Sospecha de fraude"));

        Assert.True(dto.Bloqueado);
        f.RefreshTokens.Verify(r => r.RevokeAllForUserAsync(usuario.Id, f.Ahora, default), Times.Once);
    }

    [Fact]
    public async Task Movimientos_DeCuentaAjena_LanzaForbidden()
    {
        var cuenta = new Cuenta { SocioId = Guid.NewGuid() };
        f.Cuentas.Setup(c => c.GetByIdAsync(cuenta.Id, default)).ReturnsAsync(cuenta);
        var otro = new UserContext(Guid.NewGuid(), Rol.Socio, Guid.NewGuid());
        await Assert.ThrowsAsync<ForbiddenException>(() => f.Cuenta().GetMovimientosAsync(otro, cuenta.Id, null, null, 1, 20));
    }
}
