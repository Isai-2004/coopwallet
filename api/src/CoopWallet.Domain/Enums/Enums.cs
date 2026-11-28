namespace CoopWallet.Domain.Enums;

/// <summary>Roles del sistema. Se serializan como texto en el JWT (claim "role").</summary>
public enum Rol { Socio = 1, OficialCredito = 2, Administrador = 3 }

public enum TipoCuenta { AhorroVista = 1, Aportaciones = 2 }

public enum TipoMovimiento { Credito = 1, Debito = 2 }

public enum PropositoOtp { VerificarEmail = 1, Transferencia = 2, RecuperarPassword = 3 }

public enum TipoPrestamo { Personal = 1, Consumo = 2 }

public enum EstadoSolicitud { Pendiente = 1, Aprobada = 2, Rechazada = 3 }
