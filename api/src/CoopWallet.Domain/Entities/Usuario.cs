using CoopWallet.Domain.Enums;

namespace CoopWallet.Domain.Entities;

/// <summary>Credenciales de acceso a la app. Un usuario con rol Socio está vinculado a un <see cref="Socio"/>.</summary>
public class Usuario
{
    public const int MaxIntentosFallidos = 5;
    public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(15);

    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public Rol Rol { get; set; } = Rol.Socio;
    public bool EmailVerificado { get; set; }
    public int IntentosFallidos { get; set; }
    public DateTime? BloqueadoHasta { get; set; }
    public string? FcmToken { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    public Guid? SocioId { get; set; }
    public Socio? Socio { get; set; }

    public bool EstaBloqueadoTemporalmente(DateTime ahora) => BloqueadoHasta.HasValue && BloqueadoHasta.Value > ahora;

    /// <summary>Registra un intento fallido; al llegar a 5 bloquea la cuenta 15 minutos.</summary>
    public void RegistrarIntentoFallido(DateTime ahora)
    {
        IntentosFallidos++;
        if (IntentosFallidos >= MaxIntentosFallidos)
        {
            BloqueadoHasta = ahora.Add(DuracionBloqueo);
            IntentosFallidos = 0;
        }
    }

    public void RegistrarLoginExitoso()
    {
        IntentosFallidos = 0;
        BloqueadoHasta = null;
    }

    public void Desbloquear()
    {
        IntentosFallidos = 0;
        BloqueadoHasta = null;
    }
}
