namespace CoopWallet.Application.DTOs;

public record CuentaDto(Guid Id, string Numero, string Tipo, decimal Saldo);

public record MovimientoDto(Guid Id, string Tipo, decimal Monto, decimal SaldoResultante, string Descripcion, DateTime Fecha, Guid? TransferenciaId);

public record CrearTransferenciaRequest(Guid CuentaOrigenId, string NumeroCuentaDestino, decimal Monto, string? Descripcion, string CodigoOtp);

public record TransferenciaDto(
    Guid Id, string Referencia, DateTime Fecha, decimal Monto, string? Descripcion,
    string CuentaOrigen, string NombreOrigen, string CuentaDestino, string NombreDestino,
    decimal SaldoDisponible);

public record OtpEnviadoDto(string Mensaje, DateTime ExpiraEn, string EmailEnmascarado);

public record LimiteDiarioDto(decimal Limite, decimal Utilizado, decimal Disponible);

public record DestinatarioDto(string NumeroCuenta, string NombreTitular);

public record SimularPrestamoRequest(string Tipo, decimal Monto, int PlazoMeses);
public record SimulacionDto(string Tipo, decimal Monto, int PlazoMeses, decimal TasaAnual, decimal CuotaMensual, decimal TotalPagar, decimal TotalIntereses, IReadOnlyList<CuotaDto> Tabla);
public record CuotaDto(int Numero, decimal Cuota, decimal Capital, decimal Interes, decimal SaldoPendiente);

public record CrearSolicitudRequest(string Tipo, decimal Monto, int PlazoMeses, string? Destino);
public record ResolverSolicitudRequest(bool Aprobar, string Comentario);
public record SolicitudDto(
    Guid Id, string NumeroSocio, string NombreSocio, string Tipo, decimal Monto, int PlazoMeses,
    decimal TasaAnual, decimal CuotaMensual, string? Destino, string Estado, string? Comentario,
    DateTime FechaSolicitud, DateTime? FechaResolucion);

public record SocioDto(Guid Id, string NumeroSocio, string Identidad, string NombreCompleto, string? Telefono, string? Direccion,
    bool Bloqueado, string? MotivoBloqueo, string? Email, bool TieneUsuario, bool BloqueoPorIntentos, DateTime FechaIngreso, IReadOnlyList<CuentaDto> Cuentas);
public record CrearSocioRequest(string Identidad, string NombreCompleto, string? Telefono, string? Direccion, decimal DepositoInicialAhorro, decimal DepositoInicialAportaciones);
public record ActualizarSocioRequest(string NombreCompleto, string? Telefono, string? Direccion);
public record BloqueoRequest(bool Bloqueado, string? Motivo);

public record TransaccionReporteDto(Guid Id, string Referencia, DateTime Fecha, decimal Monto,
    string CuentaOrigen, string SocioOrigen, string CuentaDestino, string SocioDestino, string? Descripcion);
public record ReporteTransaccionesDto(PagedResultDto<TransaccionReporteDto> Transacciones, decimal MontoTotal, int Cantidad);
public record PagedResultDto<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total, int TotalPages);
