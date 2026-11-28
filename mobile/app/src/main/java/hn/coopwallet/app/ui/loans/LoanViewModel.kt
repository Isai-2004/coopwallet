package hn.coopwallet.app.ui.loans

import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import hn.coopwallet.app.data.CoopRepository
import hn.coopwallet.app.data.api.SimulacionDto
import hn.coopwallet.app.data.api.SolicitudDto
import kotlinx.coroutines.launch

/** Simulador de cuota (sistema francés) y solicitud de préstamo. */
class LoanViewModel(private val repo: CoopRepository) : ViewModel() {
    var tipo by mutableStateOf("Personal")
    var monto by mutableStateOf("")
    var plazo by mutableStateOf("12")
    var destino by mutableStateOf("")
    var simulacion by mutableStateOf<SimulacionDto?>(null); private set
    var solicitudes by mutableStateOf<List<SolicitudDto>>(emptyList()); private set
    var loading by mutableStateOf(false); private set
    var error by mutableStateOf<String?>(null); private set
    var info by mutableStateOf<String?>(null); private set

    val plazoMaximo: Int get() = if (tipo == "Personal") 36 else 24
    val tasa: String get() = if (tipo == "Personal") "18 %" else "15 %"

    fun cargarSolicitudes() {
        viewModelScope.launch { repo.solicitudes().onSuccess { solicitudes = it.items } }
    }

    private fun valores(): Pair<Double, Int>? {
        val m = monto.replace(",", "").toDoubleOrNull()
        val p = plazo.toIntOrNull()
        error = when {
            m == null || m <= 0 -> "Ingrese un monto válido."
            p == null || p < 1 || p > plazoMaximo -> "El plazo debe ser de 1 a $plazoMaximo meses."
            else -> null
        }
        return if (error == null) m!! to p!! else null
    }

    fun simular() {
        val (m, p) = valores() ?: return
        loading = true; info = null
        viewModelScope.launch {
            repo.simular(tipo, m, p).onSuccess { simulacion = it }.onFailure { error = it.message }
            loading = false
        }
    }

    fun solicitar() {
        val (m, p) = valores() ?: return
        loading = true; info = null
        viewModelScope.launch {
            repo.solicitarPrestamo(tipo, m, p, destino.ifBlank { null })
                .onSuccess { info = "Solicitud enviada. Un oficial de créditos la revisará."; simulacion = null; cargarSolicitudes() }
                .onFailure { error = it.message }
            loading = false
        }
    }
}
