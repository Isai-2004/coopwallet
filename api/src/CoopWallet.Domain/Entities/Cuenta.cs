using CoopWallet.Domain.Enums;
using CoopWallet.Domain.Exceptions;

namespace CoopWallet.Domain.Entities;

public class Cuenta
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Numero { get; set; } = string.Empty;
    public TipoCuenta Tipo { get; set; }
    public decimal Saldo { get; private set; }
    public Guid SocioId { get; set; }
    public Socio? Socio { get; set; }
    public DateTime AbiertaEn { get; set; } = DateTime.UtcNow;
    /// <summary>Token de concurrencia optimista: evita que dos operaciones simultáneas pisen el saldo.</summary>
    public Guid Version { get; set; } = Guid.NewGuid();

    public List<Movimiento> Movimientos { get; set; } = [];

    public Cuenta() { }
    public Cuenta(decimal saldoInicial) { Saldo = saldoInicial; }

    /// <summary>Solo las cuentas de ahorro a la vista pueden enviar transferencias.</summary>
    public bool PermiteTransferirDesde => Tipo == TipoCuenta.AhorroVista;

    public Movimiento Debitar(decimal monto, string descripcion, DateTime fecha, Guid? transferenciaId = null)
    {
        if (monto <= 0) throw new DomainException("El monto debe ser mayor que cero.");
        if (Saldo < monto) throw new DomainException("Saldo insuficiente.");
        Saldo -= monto;
        Version = Guid.NewGuid();
        return NuevoMovimiento(TipoMovimiento.Debito, monto, descripcion, fecha, transferenciaId);
    }

    public Movimiento Acreditar(decimal monto, string descripcion, DateTime fecha, Guid? transferenciaId = null)
    {
        if (monto <= 0) throw new DomainException("El monto debe ser mayor que cero.");
        Saldo += monto;
        Version = Guid.NewGuid();
        return NuevoMovimiento(TipoMovimiento.Credito, monto, descripcion, fecha, transferenciaId);
    }

    private Movimiento NuevoMovimiento(TipoMovimiento tipo, decimal monto, string descripcion, DateTime fecha, Guid? transferenciaId)
    {
        var m = new Movimiento
        {
            CuentaId = Id,
            Tipo = tipo,
            Monto = monto,
            SaldoResultante = Saldo,
            Descripcion = descripcion,
            Fecha = fecha,
            TransferenciaId = transferenciaId
        };
        Movimientos.Add(m);
        return m;
    }
}
