package hn.coopwallet.app.ui.admin

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.Logout
import androidx.compose.material.icons.filled.*
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import hn.coopwallet.app.data.CoopRepository
import hn.coopwallet.app.data.api.CrearSocioRequest
import hn.coopwallet.app.data.api.ReporteTransaccionesDto
import hn.coopwallet.app.data.api.SocioDto
import hn.coopwallet.app.ui.components.*
import hn.coopwallet.app.ui.theme.Rojo
import hn.coopwallet.app.ui.theme.Verde
import hn.coopwallet.app.util.Fmt
import kotlinx.coroutines.launch

/** Administrador: gestión de socios, bloqueo / desbloqueo y reporte de transacciones. */
class AdminViewModel(private val repo: CoopRepository) : ViewModel() {
    var q by mutableStateOf("")
    var socios by mutableStateOf<List<SocioDto>>(emptyList()); private set
    var reporte by mutableStateOf<ReporteTransaccionesDto?>(null); private set
    var desde by mutableStateOf<String?>(null)
    var hasta by mutableStateOf<String?>(null)
    var filtroSocio by mutableStateOf("")
    var loading by mutableStateOf(false); private set
    var error by mutableStateOf<String?>(null)
    var info by mutableStateOf<String?>(null)

    fun loadSocios() {
        loading = true; error = null
        viewModelScope.launch {
            repo.socios(q).onSuccess { socios = it.items }.onFailure { error = it.message }
            loading = false
        }
    }

    fun bloqueo(s: SocioDto, bloquear: Boolean, motivo: String?, onDone: () -> Unit) {
        viewModelScope.launch {
            repo.bloqueo(s.id, bloquear, motivo)
                .onSuccess { info = if (bloquear) "Socio ${s.numeroSocio} bloqueado." else "Socio ${s.numeroSocio} desbloqueado."; onDone(); loadSocios() }
                .onFailure { error = it.message }
        }
    }

    fun crear(req: CrearSocioRequest, onDone: () -> Unit) {
        viewModelScope.launch {
            repo.crearSocio(req)
                .onSuccess { info = "Socio ${it.numeroSocio} creado. Cuenta de ahorro: ${it.cuentas.firstOrNull()?.numero}"; onDone(); loadSocios() }
                .onFailure { error = it.message }
        }
    }

    fun loadReporte() {
        loading = true; error = null
        viewModelScope.launch {
            repo.transacciones(desde, hasta, filtroSocio).onSuccess { reporte = it }.onFailure { error = it.message }
            loading = false
        }
    }
}

@Composable
fun AdminScreen(vm: AdminViewModel, onLogout: () -> Unit) {
    var tab by remember { mutableIntStateOf(0) }
    Scaffold(topBar = {
        CoopTopBar("Administración", actions = {
            IconButton(onClick = onLogout) { Icon(Icons.AutoMirrored.Filled.Logout, "Salir") }
        })
    }) { pad ->
        Column(Modifier.padding(pad).fillMaxSize()) {
            TabRow(selectedTabIndex = tab) {
                Tab(tab == 0, { tab = 0 }, text = { Text("Socios") }, icon = { Icon(Icons.Default.People, null) })
                Tab(tab == 1, { tab = 1 }, text = { Text("Transacciones") }, icon = { Icon(Icons.Default.Assessment, null) })
            }
            Column(Modifier.padding(horizontal = 12.dp)) { ErrorText(vm.error); InfoText(vm.info) }
            if (tab == 0) SociosTab(vm) else ReporteTab(vm)
        }
    }
}

@Composable
private fun SociosTab(vm: AdminViewModel) {
    LaunchedEffect(Unit) { vm.loadSocios() }
    var bloquear by remember { mutableStateOf<SocioDto?>(null) }
    var nuevo by remember { mutableStateOf(false) }
    Box(Modifier.fillMaxSize()) {
        Column {
            Row(Modifier.padding(12.dp), verticalAlignment = Alignment.CenterVertically) {
                Field(vm.q, { vm.q = it }, "Buscar por nombre, número, identidad o correo", Modifier.weight(1f))
                IconButton(onClick = vm::loadSocios) { Icon(Icons.Default.Search, "Buscar") }
            }
            if (vm.loading) Loading()
            LazyColumn(contentPadding = PaddingValues(12.dp, 0.dp, 12.dp, 88.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                items(vm.socios, key = { it.id }) { s ->
                    Card(Modifier.fillMaxWidth()) {
                        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                            Row(verticalAlignment = Alignment.CenterVertically) {
                                Column(Modifier.weight(1f)) {
                                    Text(s.nombreCompleto, fontWeight = FontWeight.Bold)
                                    Text("${s.numeroSocio} · ID ${s.identidad}", style = MaterialTheme.typography.bodySmall)
                                    Text(s.email ?: "Sin usuario en la app", style = MaterialTheme.typography.bodySmall)
                                }
                                if (s.bloqueado) Icon(Icons.Default.Lock, "Bloqueado", tint = Rojo)
                                else if (s.bloqueoPorIntentos) Icon(Icons.Default.LockClock, "Bloqueo por intentos", tint = Rojo)
                                else Icon(Icons.Default.LockOpen, "Activo", tint = Verde)
                            }
                            s.cuentas.forEach { c -> Text("${Fmt.tipoCuenta(c.tipo)} ${c.numero}: ${Fmt.lps(c.saldo)}", style = MaterialTheme.typography.bodySmall) }
                            s.motivoBloqueo?.let { Text("Motivo: $it", color = Rojo, style = MaterialTheme.typography.bodySmall) }
                            if (s.bloqueado || s.bloqueoPorIntentos)
                                OutlinedButton(onClick = { vm.bloqueo(s, false, null) {} }) { Text("Desbloquear") }
                            else
                                OutlinedButton(onClick = { bloquear = s }) { Text("Bloquear") }
                        }
                    }
                }
            }
        }
        ExtendedFloatingActionButton(
            onClick = { nuevo = true }, icon = { Icon(Icons.Default.PersonAdd, null) }, text = { Text("Nuevo socio") },
            modifier = Modifier.align(Alignment.BottomEnd).padding(16.dp)
        )
    }

    bloquear?.let { s ->
        var motivo by remember(s.id) { mutableStateOf("") }
        AlertDialog(
            onDismissRequest = { bloquear = null },
            title = { Text("Bloquear a ${s.nombreCompleto}") },
            text = { Field(motivo, { motivo = it }, "Motivo del bloqueo", singleLine = false) },
            confirmButton = { TextButton(enabled = motivo.isNotBlank(), onClick = { vm.bloqueo(s, true, motivo) { bloquear = null } }) { Text("Bloquear") } },
            dismissButton = { TextButton(onClick = { bloquear = null }) { Text("Cancelar") } }
        )
    }

    if (nuevo) {
        var identidad by remember { mutableStateOf("") }
        var nombre by remember { mutableStateOf("") }
        var tel by remember { mutableStateOf("") }
        var dir by remember { mutableStateOf("") }
        var ahorro by remember { mutableStateOf("0") }
        var aport by remember { mutableStateOf("0") }
        AlertDialog(
            onDismissRequest = { nuevo = false },
            title = { Text("Nuevo socio") },
            text = {
                Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                    Field(identidad, { identidad = it.filter(Char::isDigit).take(13) }, "Identidad (13 dígitos)", keyboard = KeyboardType.Number)
                    Field(nombre, { nombre = it }, "Nombre completo")
                    Field(tel, { tel = it }, "Teléfono", keyboard = KeyboardType.Phone)
                    Field(dir, { dir = it }, "Dirección")
                    Field(ahorro, { ahorro = it }, "Depósito inicial ahorro (L)", keyboard = KeyboardType.Decimal)
                    Field(aport, { aport = it }, "Aportación inicial (L)", keyboard = KeyboardType.Decimal)
                }
            },
            confirmButton = {
                TextButton(onClick = {
                    vm.crear(CrearSocioRequest(identidad, nombre, tel.ifBlank { null }, dir.ifBlank { null },
                        ahorro.toDoubleOrNull() ?: 0.0, aport.toDoubleOrNull() ?: 0.0)) { nuevo = false }
                }) { Text("Crear") }
            },
            dismissButton = { TextButton(onClick = { nuevo = false }) { Text("Cancelar") } }
        )
    }
}

@Composable
private fun ReporteTab(vm: AdminViewModel) {
    LaunchedEffect(Unit) { vm.loadReporte() }
    Column {
        Row(Modifier.padding(12.dp), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            DateField("Desde", vm.desde, { vm.desde = it; vm.loadReporte() }, Modifier.weight(1f))
            DateField("Hasta", vm.hasta, { vm.hasta = it; vm.loadReporte() }, Modifier.weight(1f))
        }
        Row(Modifier.padding(horizontal = 12.dp), verticalAlignment = Alignment.CenterVertically) {
            Field(vm.filtroSocio, { vm.filtroSocio = it.uppercase() }, "N.° de socio (opcional)", Modifier.weight(1f))
            IconButton(onClick = vm::loadReporte) { Icon(Icons.Default.Search, "Filtrar") }
        }
        val r = vm.reporte
        if (r == null) { if (vm.loading) Loading() } else {
            Card(Modifier.padding(12.dp).fillMaxWidth(), colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.primaryContainer)) {
                Row(Modifier.padding(16.dp)) {
                    Column(Modifier.weight(1f)) { Text("Transacciones"); Text("${r.cantidad}", fontWeight = FontWeight.Bold, style = MaterialTheme.typography.titleLarge) }
                    Column(Modifier.weight(1f)) { Text("Monto total"); Text(Fmt.lps(r.montoTotal), fontWeight = FontWeight.Bold, style = MaterialTheme.typography.titleLarge) }
                }
            }
            if (vm.loading) Loading()
            else if (r.transacciones.items.isEmpty()) EmptyState("No hay transacciones en el período.")
            LazyColumn(contentPadding = PaddingValues(12.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                items(r.transacciones.items, key = { it.id }) { t ->
                    Card(Modifier.fillMaxWidth()) {
                        Column(Modifier.padding(14.dp)) {
                            Row {
                                Text(t.referencia, Modifier.weight(1f), fontWeight = FontWeight.SemiBold)
                                Text(Fmt.lps(t.monto), fontWeight = FontWeight.Bold, color = Verde)
                            }
                            Text("${t.socioOrigen} (${t.cuentaOrigen}) → ${t.socioDestino} (${t.cuentaDestino})", style = MaterialTheme.typography.bodySmall)
                            Text(Fmt.fechaHora(t.fecha), style = MaterialTheme.typography.bodySmall)
                        }
                    }
                }
            }
        }
    }
}
