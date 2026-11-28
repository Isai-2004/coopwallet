package hn.coopwallet.app.ui.home

import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import hn.coopwallet.app.data.CoopRepository
import hn.coopwallet.app.data.api.CuentaDto
import hn.coopwallet.app.data.api.MovimientoDto
import kotlinx.coroutines.launch

class HomeViewModel(private val repo: CoopRepository) : ViewModel() {
    var cuentas by mutableStateOf<List<CuentaDto>>(emptyList()); private set
    var loading by mutableStateOf(false); private set
    var error by mutableStateOf<String?>(null); private set

    val nombre: String get() = repo.store.usuario?.nombreCompleto ?: ""
    val numeroSocio: String get() = repo.store.usuario?.numeroSocio ?: ""

    fun load() {
        loading = true; error = null
        viewModelScope.launch {
            repo.cuentas().onSuccess { cuentas = it }.onFailure { error = it.message }
            loading = false
        }
    }
}

class MovimientosViewModel(private val repo: CoopRepository) : ViewModel() {
    var items by mutableStateOf<List<MovimientoDto>>(emptyList()); private set
    var loading by mutableStateOf(false); private set
    var error by mutableStateOf<String?>(null); private set
    var desde by mutableStateOf<String?>(null)
    var hasta by mutableStateOf<String?>(null)

    fun load(cuentaId: String) {
        loading = true; error = null
        viewModelScope.launch {
            repo.movimientos(cuentaId, desde, hasta).onSuccess { items = it.items }.onFailure { error = it.message }
            loading = false
        }
    }
}
