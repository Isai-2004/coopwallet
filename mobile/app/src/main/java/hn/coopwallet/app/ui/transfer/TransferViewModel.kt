package hn.coopwallet.app.ui.transfer

import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import hn.coopwallet.app.data.CoopRepository
import hn.coopwallet.app.data.api.*
import kotlinx.coroutines.Job
import kotlinx.coroutines.launch
import java.util.UUID

enum class Paso { Formulario, Otp, Exito }

/**
 * Flujo de transferencia: formulario → OTP por correo → confirmación → comprobante.
 * La Idempotency-Key se genera una vez por intento, así un reintento por mala conexión no duplica el débito.
 */
class TransferViewModel(private val repo: CoopRepository) : ViewModel() {
    var paso by mutableStateOf(Paso.Formulario); private set
    var cuentas by mutableStateOf<List<CuentaDto>>(emptyList()); private set
    var origen by mutableStateOf<CuentaDto?>(null)
    var destino by mutableStateOf("")
    var destinatario by mutableStateOf<DestinatarioDto?>(null); private set
    var monto by mutableStateOf("")
    var descripcion by mutableStateOf("")
    var limite by mutableStateOf<LimiteDiarioDto?>(null); private set
    var otpInfo by mutableStateOf<String?>(null); private set
    var resultado by mutableStateOf<TransferenciaDto?>(null); private set
    var loading by mutableStateOf(false); private set
    var error by mutableStateOf<String?>(null)

    private var idempotencyKey = UUID.randomUUID().toString()

    fun init() {
        viewModelScope.launch {
            repo.cuentas().onSuccess { lista ->
                cuentas = lista.filter { it.tipo == "AhorroVista" }
                if (origen == null) origen = cuentas.firstOrNull()
            }.onFailure { error = it.message }
            repo.limite().onSuccess { limite = it }
        }
    }

    private var busqueda: Job? = null

    /** Se llama en cada tecla: solo vale la respuesta del número que sigue escrito (las anteriores llegan tarde y se ignoran). */
    fun buscarDestinatario() {
        destinatario = null
        error = null
        busqueda?.cancel()
        val numero = destino.trim()
        if (numero.length < 6) return
        busqueda = viewModelScope.launch {
            repo.destinatario(numero)
                .onSuccess { if (destino.trim() == numero) destinatario = it }
                .onFailure { if (destino.trim() == numero) error = it.message }
        }
    }

    fun continuar() {
        val m = monto.replace(",", "").toDoubleOrNull()
        val o = origen
        error = when {
            o == null -> "Seleccione la cuenta de origen."
            destino.isBlank() -> "Ingrese la cuenta destino."
            destinatario == null -> "Verifique la cuenta destino."
            m == null || m <= 0 -> "Ingrese un monto válido."
            m > o.saldo -> "Saldo insuficiente."
            limite != null && m > limite!!.disponible -> "Supera su límite diario disponible (${hn.coopwallet.app.util.Fmt.lps(limite!!.disponible)})."
            else -> null
        }
        if (error != null) return
        loading = true
        viewModelScope.launch {
            repo.solicitarOtp()
                .onSuccess { otpInfo = "Enviamos un código a ${it.emailEnmascarado}. Vence en 5 minutos."; paso = Paso.Otp; idempotencyKey = UUID.randomUUID().toString() }
                .onFailure { error = it.message }
            loading = false
        }
    }

    fun reenviarOtp() {
        viewModelScope.launch {
            repo.solicitarOtp().onSuccess { otpInfo = "Código reenviado a ${it.emailEnmascarado}." }.onFailure { error = it.message }
        }
    }

    fun confirmar(codigo: String, onExito: (TransferenciaDto) -> Unit) {
        val o = origen ?: return
        loading = true; error = null
        viewModelScope.launch {
            val req = CrearTransferenciaRequest(o.id, destino.trim(), monto.replace(",", "").toDouble(), descripcion.ifBlank { null }, codigo)
            repo.transferir(req, idempotencyKey)
                .onSuccess { resultado = it; paso = Paso.Exito; onExito(it) }
                .onFailure { error = it.message }
            loading = false
        }
    }

    fun volverAFormulario() { paso = Paso.Formulario; error = null }
}

class ComprobanteViewModel(private val repo: CoopRepository) : ViewModel() {
    var data by mutableStateOf<TransferenciaDto?>(null); private set
    var error by mutableStateOf<String?>(null); private set

    fun load(id: String) {
        viewModelScope.launch { repo.transferencia(id).onSuccess { data = it }.onFailure { error = it.message } }
    }
}
