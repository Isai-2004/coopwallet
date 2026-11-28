using CoopWallet.Domain.Enums;

namespace CoopWallet.Domain.Entities;

/// <summary>Código de un solo uso (6 dígitos) enviado por correo. Se guarda solo su hash.</summary>
public class CodigoOtp
{
    public const int MaxIntentos = 3;

    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UsuarioId { get; set; }
    public PropositoOtp Proposito { get; set; }
    public string CodigoHash { get; set; } = string.Empty;
    public DateTime ExpiraEn { get; set; }
    public bool Usado { get; set; }
    public int Intentos { get; set; }
    public DateTime CreadoEn { get; set; }

    public bool EsUtilizable(DateTime ahora) => !Usado && ExpiraEn > ahora && Intentos < MaxIntentos;
}
