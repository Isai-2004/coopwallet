package hn.coopwallet.app.ui.loans

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.unit.dp
import hn.coopwallet.app.data.api.SolicitudDto
import hn.coopwallet.app.ui.components.*
import hn.coopwallet.app.ui.theme.Dorado
import hn.coopwallet.app.ui.theme.Rojo
import hn.coopwallet.app.ui.theme.Verde
import hn.coopwallet.app.util.Fmt

@Composable
fun LoanScreen(vm: LoanViewModel, onBack: () -> Unit) {
    LaunchedEffect(Unit) { vm.cargarSolicitudes() }
    var tab by remember { mutableIntStateOf(0) }
    Scaffold(topBar = { CoopTopBar("Préstamos", onBack) }) { pad ->
        Column(Modifier.padding(pad).fillMaxSize()) {
            TabRow(selectedTabIndex = tab) {
                Tab(tab == 0, { tab = 0 }, text = { Text("Simular y solicitar") })
                Tab(tab == 1, { tab = 1 }, text = { Text("Mis solicitudes") })
            }
            if (tab == 0) SimuladorTab(vm) else SolicitudesTab(vm.solicitudes)
        }
    }
}

@Composable
private fun SimuladorTab(vm: LoanViewModel) {
    LazyColumn(contentPadding = PaddingValues(20.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
        item {
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                FilterChip(vm.tipo == "Personal", { vm.tipo = "Personal" }, label = { Text("Personal · 18 % · 36 m") })
                FilterChip(vm.tipo == "Consumo", { vm.tipo = "Consumo" }, label = { Text("Consumo · 15 % · 24 m") })
            }
        }
        item { Field(vm.monto, { vm.monto = it.filter { c -> c.isDigit() || c == '.' } }, "Monto (L)", keyboard = KeyboardType.Decimal, supporting = "Entre L 1,000 y L 500,000") }
        item { Field(vm.plazo, { vm.plazo = it.filter(Char::isDigit).take(2) }, "Plazo en meses", keyboard = KeyboardType.Number, supporting = "Máximo ${vm.plazoMaximo} meses · tasa anual ${vm.tasa}") }
        item { Field(vm.destino, { vm.destino = it.take(250) }, "Destino del préstamo (opcional)") }
        item { Column { ErrorText(vm.error); InfoText(vm.info) } }
        item {
            Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                OutlinedButton(onClick = vm::simular, modifier = Modifier.weight(1f).height(50.dp), enabled = !vm.loading) { Text("Simular cuota") }
                Button(onClick = vm::solicitar, modifier = Modifier.weight(1f).height(50.dp), enabled = !vm.loading) { Text("Solicitar") }
            }
        }
        vm.simulacion?.let { s ->
            item {
                Card(colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.primaryContainer)) {
                    Column(Modifier.padding(16.dp).fillMaxWidth()) {
                        Text("Cuota mensual estimada")
                        Text(Fmt.lps(s.cuotaMensual), style = MaterialTheme.typography.headlineMedium, fontWeight = FontWeight.Bold, color = Verde)
                        Text("Total a pagar: ${Fmt.lps(s.totalPagar)}")
                        Text("Intereses: ${Fmt.lps(s.totalIntereses)} · Tasa ${Fmt.porcentaje(s.tasaAnual)} anual")
                    }
                }
            }
            item { Text("Tabla de amortización", style = MaterialTheme.typography.titleMedium) }
            item {
                Row { listOf("N.°", "Cuota", "Capital", "Interés", "Saldo").forEach { Text(it, Modifier.weight(1f), fontWeight = FontWeight.Bold, style = MaterialTheme.typography.bodySmall) } }
            }
            items(s.tabla) { c ->
                Row {
                    Text("${c.numero}", Modifier.weight(1f), style = MaterialTheme.typography.bodySmall)
                    listOf(c.cuota, c.capital, c.interes, c.saldoPendiente).forEach {
                        Text("%,.2f".format(it), Modifier.weight(1f), style = MaterialTheme.typography.bodySmall)
                    }
                }
            }
        }
    }
}

@Composable
fun EstadoChip(estado: String) {
    val color = when (estado) { "Aprobada" -> Verde; "Rechazada" -> Rojo; else -> Dorado }
    AssistChip(onClick = {}, label = { Text(estado, color = color, fontWeight = FontWeight.Bold) })
}

@Composable
private fun SolicitudesTab(lista: List<SolicitudDto>) {
    if (lista.isEmpty()) { EmptyState("Aún no tiene solicitudes."); return }
    LazyColumn(contentPadding = PaddingValues(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
        items(lista, key = { it.id }) { s ->
            Card(Modifier.fillMaxWidth()) {
                Column(Modifier.padding(16.dp)) {
                    Row {
                        Column(Modifier.weight(1f)) {
                            Text("Préstamo ${s.tipo}", fontWeight = FontWeight.Bold)
                            Text("${Fmt.lps(s.monto)} · ${s.plazoMeses} meses · cuota ${Fmt.lps(s.cuotaMensual)}")
                            Text("Solicitado: ${Fmt.fecha(s.fechaSolicitud)}", style = MaterialTheme.typography.bodySmall)
                        }
                        EstadoChip(s.estado)
                    }
                    s.comentario?.let { Text("Comentario del oficial: $it", style = MaterialTheme.typography.bodyMedium) }
                }
            }
        }
    }
}
