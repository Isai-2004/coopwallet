using CoopWallet.Domain.Enums;

namespace CoopWallet.Domain.Entities;

public class Movimiento
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CuentaId { get; set; }
    public Cuenta? Cuenta { get; set; }
    public TipoMovimiento Tipo { get; set; }
    public decimal Monto { get; set; }
    public decimal SaldoResultante { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public Guid? TransferenciaId { get; set; }
}
