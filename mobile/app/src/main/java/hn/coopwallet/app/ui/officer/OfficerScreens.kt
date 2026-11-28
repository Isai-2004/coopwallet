package hn.coopwallet.app.ui.officer

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.Logout
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import hn.coopwallet.app.data.CoopRepository
import hn.coopwallet.app.data.api.SolicitudDto
import hn.coopwallet.app.ui.components.*
import hn.coopwallet.app.ui.loans.EstadoChip
import hn.coopwallet.app.util.Fmt
import kotlinx.coroutines.launch

/** Oficial de créditos: lista solicitudes y las aprueba o rechaza con comentario. */
class OfficerViewModel(private val repo: CoopRepository) : ViewModel() {
    var filtro by mutableStateOf<String?>("Pendiente")
    var items by mutableStateOf<List<SolicitudDto>>(emptyList()); private set
    var loading by mutableStateOf(false); private set
    var error by mutableStateOf<String?>(null)
    var info by mutableStateOf<String?>(null)
    val nombre: String get() = repo.store.usuario?.email ?: ""

    fun load() {
        loading = true; error = null
        viewModelScope.launch {
            repo.solicitudes(filtro).onSuccess { items = it.items }.onFailure { error = it.message }
            loading = false
        }
    }

    fun resolver(id: String, aprobar: Boolean, comentario: String, onDone: () -> Unit) {
        viewModelScope.launch {
            repo.resolver(id, aprobar, comentario)
                .onSuccess { info = if (aprobar) "Préstamo aprobado y desembolsado." else "Solicitud rechazada."; onDone(); load() }
                .onFailure { error = it.message }
        }
    }
}

@Composable
fun OfficerScreen(vm: OfficerViewModel, onLogout: () -> Unit) {
    LaunchedEffect(vm.filtro) { vm.load() }
    var seleccion by remember { mutableStateOf<Pair<SolicitudDto, Boolean>?>(null) }
    Scaffold(topBar = {
        CoopTopBar("Oficial de créditos", actions = {
            IconButton(onClick = vm::load) { Icon(Icons.Default.Refresh, "Actualizar") }
            IconButton(onClick = onLogout) { Icon(Icons.AutoMirrored.Filled.Logout, "Salir") }
        })
    }) { pad ->
        Column(Modifier.padding(pad).fillMaxSize()) {
            Row(Modifier.padding(12.dp), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                listOf("Pendiente", "Aprobada", "Rechazada", null).forEach { f ->
                    FilterChip(vm.filtro == f, { vm.filtro = f }, label = { Text(f ?: "Todas") })
                }
            }
            Column(Modifier.padding(horizontal = 12.dp)) { ErrorText(vm.error); InfoText(vm.info) }
            if (vm.loading) Loading() else if (vm.items.isEmpty()) EmptyState("No hay solicitudes.")
            LazyColumn(contentPadding = PaddingValues(12.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                items(vm.items, key = { it.id }) { s ->
                    Card(Modifier.fillMaxWidth()) {
                        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                            Row {
                                Column(Modifier.weight(1f)) {
                                    Text(s.nombreSocio, fontWeight = FontWeight.Bold)
                                    Text("Socio ${s.numeroSocio}", style = MaterialTheme.typography.bodySmall)
                                }
                                EstadoChip(s.estado)
                            }
                            Text("Préstamo ${s.tipo} · ${Fmt.lps(s.monto)} · ${s.plazoMeses} meses")
                            Text("Cuota: ${Fmt.lps(s.cuotaMensual)} · Tasa ${Fmt.porcentaje(s.tasaAnual)}")
                            s.destino?.let { Text("Destino: $it") }
                            Text("Solicitado: ${Fmt.fecha(s.fechaSolicitud)}", style = MaterialTheme.typography.bodySmall)
                            s.comentario?.let { Text("Comentario: $it", style = MaterialTheme.typography.bodySmall) }
                            if (s.estado == "Pendiente") Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                                OutlinedButton(onClick = { seleccion = s to false }, modifier = Modifier.weight(1f)) { Text("Rechazar") }
                                Button(onClick = { seleccion = s to true }, modifier = Modifier.weight(1f)) { Text("Aprobar") }
                            }
                        }
                    }
                }
            }
        }
    }

    seleccion?.let { (s, aprobar) ->
        var comentario by remember(s.id) { mutableStateOf("") }
        AlertDialog(
            onDismissRequest = { seleccion = null },
            title = { Text(if (aprobar) "Aprobar préstamo" else "Rechazar préstamo") },
            text = {
                Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                    Text("${s.nombreSocio} · ${Fmt.lps(s.monto)}")
                    if (aprobar) Text("El monto se acreditará en la cuenta de ahorro del socio.", style = MaterialTheme.typography.bodySmall)
                    Field(comentario, { comentario = it.take(500) }, "Comentario (obligatorio)", singleLine = false)
                }
            },
            confirmButton = {
                TextButton(enabled = comentario.isNotBlank(), onClick = { vm.resolver(s.id, aprobar, comentario) { seleccion = null } }) {
                    Text(if (aprobar) "Aprobar" else "Rechazar")
                }
            },
            dismissButton = { TextButton(onClick = { seleccion = null }) { Text("Cancelar") } }
        )
    }
}
