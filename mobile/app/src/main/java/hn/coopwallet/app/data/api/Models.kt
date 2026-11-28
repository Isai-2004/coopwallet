package hn.coopwallet.app.data.api

// DTOs que reflejan exactamente los contratos JSON de la API.

data class ApiResponse<T>(
    val success: Boolean,
    val data: T?,
    val message: String?,
    val errors: Map<String, List<String>>?
)

data class PagedResult<T>(val items: List<T>, val page: Int, val pageSize: Int, val total: Int, val totalPages: Int)

// ---------- Auth ----------
data class RegisterRequest(val numeroSocio: String, val identidad: String, val email: String, val password: String)
data class VerifyEmailRequest(val email: String, val codigo: String)
data class EmailRequest(val email: String)
data class LoginRequest(val email: String, val password: String)
data class RefreshRequest(val refreshToken: String)
data class ResetPasswordRequest(val email: String, val codigo: String, val nuevaPassword: String)
data class DeviceTokenRequest(val fcmToken: String)

data class UsuarioDto(
    val id: String, val email: String, val rol: String,
    val socioId: String?, val numeroSocio: String?, val nombreCompleto: String?
)

data class AuthResponse(
    val accessToken: String, val accessTokenExpiraEn: String,
    val refreshToken: String, val refreshTokenExpiraEn: String,
    val usuario: UsuarioDto
)

data class OtpEnviadoDto(val mensaje: String, val expiraEn: String, val emailEnmascarado: String)

// ---------- Cuentas ----------
data class CuentaDto(val id: String, val numero: String, val tipo: String, val saldo: Double)
data class MovimientoDto(
    val id: String, val tipo: String, val monto: Double, val saldoResultante: Double,
    val descripcion: String, val fecha: String, val transferenciaId: String?
)

// ---------- Transferencias ----------
data class CrearTransferenciaRequest(
    val cuentaOrigenId: String, val numeroCuentaDestino: String, val monto: Double,
    val descripcion: String?, val codigoOtp: String
)
data class TransferenciaDto(
    val id: String, val referencia: String, val fecha: String, val monto: Double, val descripcion: String?,
    val cuentaOrigen: String, val nombreOrigen: String, val cuentaDestino: String, val nombreDestino: String,
    val saldoDisponible: Double
)
data class LimiteDiarioDto(val limite: Double, val utilizado: Double, val disponible: Double)
data class DestinatarioDto(val numeroCuenta: String, val nombreTitular: String)

// ---------- Préstamos ----------
data class SimularPrestamoRequest(val tipo: String, val monto: Double, val plazoMeses: Int)
data class CuotaDto(val numero: Int, val cuota: Double, val capital: Double, val interes: Double, val saldoPendiente: Double)
data class SimulacionDto(
    val tipo: String, val monto: Double, val plazoMeses: Int, val tasaAnual: Double, val cuotaMensual: Double,
    val totalPagar: Double, val totalIntereses: Double, val tabla: List<CuotaDto>
)
data class CrearSolicitudRequest(val tipo: String, val monto: Double, val plazoMeses: Int, val destino: String?)
data class ResolverSolicitudRequest(val aprobar: Boolean, val comentario: String)
data class SolicitudDto(
    val id: String, val numeroSocio: String, val nombreSocio: String, val tipo: String, val monto: Double,
    val plazoMeses: Int, val tasaAnual: Double, val cuotaMensual: Double, val destino: String?, val estado: String,
    val comentario: String?, val fechaSolicitud: String, val fechaResolucion: String?
)

// ---------- Administración ----------
data class SocioDto(
    val id: String, val numeroSocio: String, val identidad: String, val nombreCompleto: String,
    val telefono: String?, val direccion: String?, val bloqueado: Boolean, val motivoBloqueo: String?,
    val email: String?, val tieneUsuario: Boolean, val bloqueoPorIntentos: Boolean, val fechaIngreso: String,
    val cuentas: List<CuentaDto>
)
data class CrearSocioRequest(
    val identidad: String, val nombreCompleto: String, val telefono: String?, val direccion: String?,
    val depositoInicialAhorro: Double, val depositoInicialAportaciones: Double
)
data class BloqueoRequest(val bloqueado: Boolean, val motivo: String?)
data class TransaccionReporteDto(
    val id: String, val referencia: String, val fecha: String, val monto: Double,
    val cuentaOrigen: String, val socioOrigen: String, val cuentaDestino: String, val socioDestino: String,
    val descripcion: String?
)
data class ReporteTransaccionesDto(val transacciones: PagedResult<TransaccionReporteDto>, val montoTotal: Double, val cantidad: Int)
