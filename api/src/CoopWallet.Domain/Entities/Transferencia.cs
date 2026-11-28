namespace CoopWallet.Domain.Entities;

public class Transferencia
{
    /// <summary>Límite diario de transferencias por socio (Lps.).</summary>
    public const decimal LimiteDiario = 10_000m;

    public Guid Id { get; set; } = Guid.NewGuid();
    public string Referencia { get; set; } = string.Empty;
    public Guid CuentaOrigenId { get; set; }
    public Cuenta? CuentaOrigen { get; set; }
    public Guid CuentaDestinoId { get; set; }
    public Cuenta? CuentaDestino { get; set; }
    public decimal Monto { get; set; }
    public string? Descripcion { get; set; }
    public DateTime Fecha { get; set; }
    public Guid UsuarioId { get; set; }
    /// <summary>Valor del encabezado Idempotency-Key enviado por la app (único por usuario).</summary>
    public string IdempotencyKey { get; set; } = string.Empty;
}
