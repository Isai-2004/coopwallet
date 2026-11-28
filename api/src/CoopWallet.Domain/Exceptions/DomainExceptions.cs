namespace CoopWallet.Domain.Exceptions;

/// <summary>Violación de una regla de negocio (HTTP 422).</summary>
public class DomainException(string message) : Exception(message);

/// <summary>Recurso inexistente (HTTP 404).</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>Usuario autenticado sin permiso sobre el recurso (HTTP 403).</summary>
public class ForbiddenException(string message = "No tiene permiso para realizar esta operación.") : Exception(message);

/// <summary>Credenciales o token inválidos (HTTP 401).</summary>
public class UnauthorizedException(string message) : Exception(message);

/// <summary>Conflicto con el estado actual del recurso (HTTP 409).</summary>
public class ConflictException(string message) : Exception(message);

/// <summary>Cuenta bloqueada temporalmente o por la cooperativa (HTTP 423).</summary>
public class AccountLockedException(string message) : Exception(message);
