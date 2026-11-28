using CoopWallet.Domain.Enums;
using CoopWallet.Domain.Exceptions;

namespace CoopWallet.Domain.Entities;

public class SolicitudPrestamo
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SocioId { get; set; }
    public Socio? Socio { get; set; }
    public TipoPrestamo Tipo { get; set; }
    public decimal Monto { get; set; }
    public int PlazoMeses { get; set; }
    public decimal TasaAnual { get; set; }
    public decimal CuotaMensual { get; set; }
    public string? Destino { get; set; }
    public EstadoSolicitud Estado { get; set; } = EstadoSolicitud.Pendiente;
    public string? Comentario { get; set; }
    public Guid? OficialId { get; set; }
    public DateTime FechaSolicitud { get; set; }
    public DateTime? FechaResolucion { get; set; }

    public void Resolver(bool aprobar, string comentario, Guid oficialId, DateTime fecha)
    {
        if (Estado != EstadoSolicitud.Pendiente)
            throw new DomainException("La solicitud ya fue resuelta.");
        if (string.IsNullOrWhiteSpace(comentario))
            throw new DomainException("El comentario es obligatorio.");
        Estado = aprobar ? EstadoSolicitud.Aprobada : EstadoSolicitud.Rechazada;
        Comentario = comentario.Trim();
        OficialId = oficialId;
        FechaResolucion = fecha;
    }
}
