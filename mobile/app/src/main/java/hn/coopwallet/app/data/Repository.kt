package hn.coopwallet.app.data

import com.google.gson.Gson
import hn.coopwallet.app.data.api.*
import hn.coopwallet.app.data.session.TokenStore
import retrofit2.Response
import java.io.IOException
import java.util.UUID

/** Excepción con el mensaje de la API listo para mostrar al usuario. */
class ApiException(message: String, val code: Int = 0, val errors: Map<String, List<String>>? = null) : Exception(message)

/**
 * Repositorio único de la app (capa de datos del patrón MVVM).
 * Convierte las respuestas HTTP en Result<T> con mensajes legibles.
 */
class CoopRepository(private val api: CoopWalletApi, val store: TokenStore) {
    private val gson = Gson()

    private suspend fun <T> call(block: suspend () -> Response<ApiResponse<T>>): Result<T> = try {
        val res = block()
        val body = res.body()
        if (res.isSuccessful && body != null && body.success) {
            @Suppress("UNCHECKED_CAST")
            Result.success(body.data ?: (Unit as T))
        } else {
            val err = res.errorBody()?.string()?.let {
                runCatching { gson.fromJson(it, ApiResponse::class.java) }.getOrNull()
            }
            val detalle = err?.errors?.values?.flatten()?.firstOrNull()
            val msg = detalle ?: err?.message ?: when (res.code()) {
                401 -> "Sesión expirada. Inicie sesión de nuevo."
                403 -> "No tiene permiso para esta operación."
                429 -> "Demasiados intentos. Espere un minuto."
                else -> "Error ${res.code()}"
            }
            @Suppress("UNCHECKED_CAST")
            Result.failure(ApiException(msg, res.code(), err?.errors as Map<String, List<String>>?))
        }
    } catch (e: IOException) {
        Result.failure(ApiException("No se pudo conectar con el servidor. Verifique su conexión."))
    } catch (e: Exception) {
        Result.failure(ApiException(e.message ?: "Error inesperado"))
    }

    // ---- Auth ----
    suspend fun login(email: String, password: String) =
        call { api.login(LoginRequest(email.trim(), password)) }.onSuccess { store.save(it); syncDeviceToken() }

    suspend fun register(numeroSocio: String, identidad: String, email: String, password: String) =
        call { api.register(RegisterRequest(numeroSocio.trim(), identidad.trim(), email.trim(), password)) }

    suspend fun verifyEmail(email: String, codigo: String) =
        call { api.verifyEmail(VerifyEmailRequest(email.trim(), codigo.trim())) }.onSuccess { store.save(it); syncDeviceToken() }

    suspend fun resendCode(email: String) = call { api.resendCode(EmailRequest(email.trim())) }
    suspend fun forgotPassword(email: String) = call { api.forgotPassword(EmailRequest(email.trim())) }
    suspend fun resetPassword(email: String, codigo: String, nueva: String) =
        call { api.resetPassword(ResetPasswordRequest(email.trim(), codigo.trim(), nueva)) }

    /** Revoca el refresh token en el servidor y borra los tokens locales. */
    suspend fun logout() {
        store.refreshToken?.let { rt -> runCatching { api.logout(RefreshRequest(rt)) } }
        store.clear()
    }

    suspend fun registerDevice(token: String) = call { api.registerDevice(DeviceTokenRequest(token)) }

    private suspend fun syncDeviceToken() {
        store.pendingFcmToken?.let { registerDevice(it) }
    }

    // ---- Socio ----
    suspend fun cuentas() = call { api.cuentas() }
    suspend fun movimientos(cuentaId: String, desde: String?, hasta: String?) = call { api.movimientos(cuentaId, desde, hasta) }
    suspend fun limite() = call { api.limite() }
    suspend fun destinatario(numero: String) = call { api.destinatario(numero.trim()) }
    suspend fun solicitarOtp() = call { api.solicitarOtp() }
    suspend fun transferir(req: CrearTransferenciaRequest, idempotencyKey: String = UUID.randomUUID().toString()) =
        call { api.transferir(idempotencyKey, req) }
    suspend fun transferencia(id: String) = call { api.transferencia(id) }

    suspend fun simular(tipo: String, monto: Double, plazo: Int) = call { api.simular(SimularPrestamoRequest(tipo, monto, plazo)) }
    suspend fun solicitarPrestamo(tipo: String, monto: Double, plazo: Int, destino: String?) =
        call { api.solicitar(CrearSolicitudRequest(tipo, monto, plazo, destino)) }
    suspend fun solicitudes(estado: String? = null) = call { api.solicitudes(estado) }

    // ---- Oficial ----
    suspend fun resolver(id: String, aprobar: Boolean, comentario: String) =
        call { api.resolver(id, ResolverSolicitudRequest(aprobar, comentario)) }

    // ---- Admin ----
    suspend fun socios(q: String?) = call { api.socios(q?.ifBlank { null }) }
    suspend fun crearSocio(req: CrearSocioRequest) = call { api.crearSocio(req) }
    suspend fun bloqueo(id: String, bloquear: Boolean, motivo: String?) = call { api.bloqueo(id, BloqueoRequest(bloquear, motivo)) }
    suspend fun transacciones(desde: String?, hasta: String?, numeroSocio: String?) =
        call { api.transacciones(desde, hasta, numeroSocio?.ifBlank { null }) }
}
