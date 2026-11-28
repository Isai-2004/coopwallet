namespace CoopWallet.Domain.Entities;

/// <summary>Socio de la cooperativa (existe en ventanilla antes de registrarse en la app).</summary>
public class Socio
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string NumeroSocio { get; set; } = string.Empty;
    public string Identidad { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Direccion { get; set; }
    /// <summary>Bloqueo administrativo: impide iniciar sesión y operar.</summary>
    public bool Bloqueado { get; set; }
    public string? MotivoBloqueo { get; set; }
    public DateTime FechaIngreso { get; set; } = DateTime.UtcNow;

    public Usuario? Usuario { get; set; }
    public List<Cuenta> Cuentas { get; set; } = [];
}
