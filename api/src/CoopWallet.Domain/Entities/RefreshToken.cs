namespace CoopWallet.Domain.Entities;

/// <summary>Refresh token rotativo. Se guarda el hash SHA-256; al usarse se revoca y se emite uno nuevo.</summary>
public class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CreadoEn { get; set; }
    public DateTime ExpiraEn { get; set; }
    public DateTime? RevocadoEn { get; set; }
    public string? ReemplazadoPorHash { get; set; }

    public bool EstaActivo(DateTime ahora) => RevocadoEn is null && ExpiraEn > ahora;
}
