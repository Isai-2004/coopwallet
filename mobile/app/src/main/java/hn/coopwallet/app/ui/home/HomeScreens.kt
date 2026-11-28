package hn.coopwallet.app.ui.home

import androidx.compose.foundation.clickable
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
import androidx.compose.ui.unit.dp
import hn.coopwallet.app.data.api.CuentaDto
import hn.coopwallet.app.ui.components.*
import hn.coopwallet.app.ui.theme.Rojo
import hn.coopwallet.app.ui.theme.Verde
import hn.coopwallet.app.util.Fmt

@Composable
fun HomeScreen(
    vm: HomeViewModel,
    biometricEnabled: Boolean,
    biometricAvailable: Boolean,
    onToggleBiometric: (Boolean) -> Unit,
    onCuenta: (CuentaDto) -> Unit,
    onTransferir: () -> Unit,
    onPrestamos: () -> Unit,
    onLogout: () -> Unit
) {
    LaunchedEffect(Unit) { vm.load() }
    var menu by remember { mutableStateOf(false) }
    Scaffold(topBar = {
        CoopTopBar("Inicio", actions = {
            IconButton(onClick = { vm.load() }) { Icon(Icons.Default.Refresh, "Actualizar") }
            IconButton(onClick = { menu = true }) { Icon(Icons.Default.MoreVert, "Menú") }
            DropdownMenu(expanded = menu, onDismissRequest = { menu = false }) {
                DropdownMenuItem(
                    text = { Text("Desbloqueo con huella") },
                    leadingIcon = { Icon(Icons.Default.Fingerprint, null) },
                    trailingIcon = { Switch(checked = biometricEnabled, onCheckedChange = null, enabled = biometricAvailable) },
                    enabled = biometricAvailable,
                    onClick = { onToggleBiometric(!biometricEnabled); menu = false }
                )
                DropdownMenuItem(text = { Text("Cerrar sesión") }, leadingIcon = { Icon(Icons.AutoMirrored.Filled.Logout, null) },
                    onClick = { menu = false; onLogout() })
            }
        })
    }) { pad ->
        LazyColumn(Modifier.padding(pad).fillMaxSize(), contentPadding = PaddingValues(16.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
            item {
                Text("Hola, ${vm.nombre.split(" ").firstOrNull() ?: ""}", style = MaterialTheme.typography.headlineSmall, fontWeight = FontWeight.Bold)
                Text("Socio ${vm.numeroSocio}", color = MaterialTheme.colorScheme.onSurfaceVariant)
            }
            item {
                val total = vm.cuentas.sumOf { it.saldo }
                Card(colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.primary)) {
                    Column(Modifier.padding(20.dp).fillMaxWidth()) {
                        Text("Saldo total", color = MaterialTheme.colorScheme.onPrimary)
                        Text(Fmt.lps(total), style = MaterialTheme.typography.headlineMedium, color = MaterialTheme.colorScheme.onPrimary, fontWeight = FontWeight.Bold)
                    }
                }
            }
            item {
                Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                    QuickAction("Transferir", Icons.Default.SwapHoriz, Modifier.weight(1f), onTransferir)
                    QuickAction("Préstamos", Icons.Default.RequestQuote, Modifier.weight(1f), onPrestamos)
                }
            }
            item { Text("Mis cuentas", style = MaterialTheme.typography.titleMedium) }
            if (vm.loading && vm.cuentas.isEmpty()) item { Loading() }
            vm.error?.let { item { ErrorText(it) } }
            items(vm.cuentas, key = { it.id }) { c ->
                Card(Modifier.fillMaxWidth().clickable { onCuenta(c) }) {
                    Row(Modifier.padding(16.dp), verticalAlignment = Alignment.CenterVertically) {
                        Icon(if (c.tipo == "AhorroVista") Icons.Default.Savings else Icons.Default.AccountBalance, null, tint = Verde)
                        Spacer(Modifier.width(12.dp))
                        Column(Modifier.weight(1f)) {
                            Text(Fmt.tipoCuenta(c.tipo), fontWeight = FontWeight.SemiBold)
                            Text("N.° ${c.numero}", style = MaterialTheme.typography.bodySmall)
                        }
                        Text(Fmt.lps(c.saldo), fontWeight = FontWeight.Bold)
                    }
                }
            }
        }
    }
}

@Composable
private fun QuickAction(text: String, icon: androidx.compose.ui.graphics.vector.ImageVector, modifier: Modifier, onClick: () -> Unit) {
    ElevatedCard(modifier.clickable(onClick = onClick)) {
        Column(Modifier.padding(16.dp).fillMaxWidth(), horizontalAlignment = Alignment.CenterHorizontally) {
            Icon(icon, null, tint = Verde, modifier = Modifier.size(32.dp))
            Text(text)
        }
    }
}

@Composable
fun MovimientosScreen(vm: MovimientosViewModel, cuentaId: String, titulo: String, onBack: () -> Unit, onComprobante: (String) -> Unit) {
    LaunchedEffect(cuentaId) { vm.load(cuentaId) }
    Scaffold(topBar = { CoopTopBar(titulo, onBack) }) { pad ->
        Column(Modifier.padding(pad).fillMaxSize()) {
            Row(Modifier.padding(12.dp), horizontalArrangement = Arrangement.spacedBy(8.dp), verticalAlignment = Alignment.CenterVertically) {
                DateField("Desde", vm.desde, { vm.desde = it; vm.load(cuentaId) }, Modifier.weight(1f))
                DateField("Hasta", vm.hasta, { vm.hasta = it; vm.load(cuentaId) }, Modifier.weight(1f))
            }
            ErrorText(vm.error)
            if (vm.loading) Loading()
            else if (vm.items.isEmpty()) EmptyState("No hay movimientos en el período seleccionado.")
            LazyColumn(contentPadding = PaddingValues(horizontal = 12.dp, vertical = 4.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                items(vm.items, key = { it.id }) { m ->
                    val credito = m.tipo == "Credito"
                    Card(Modifier.fillMaxWidth().then(
                        if (m.transferenciaId != null) Modifier.clickable { onComprobante(m.transferenciaId) } else Modifier)) {
                        Row(Modifier.padding(14.dp), verticalAlignment = Alignment.CenterVertically) {
                            Icon(if (credito) Icons.Default.ArrowDownward else Icons.Default.ArrowUpward, null, tint = if (credito) Verde else Rojo)
                            Spacer(Modifier.width(10.dp))
                            Column(Modifier.weight(1f)) {
                                Text(m.descripcion, fontWeight = FontWeight.Medium)
                                Text(Fmt.fechaHora(m.fecha), style = MaterialTheme.typography.bodySmall)
                                if (m.transferenciaId != null) Text("Ver comprobante", style = MaterialTheme.typography.labelSmall, color = Verde)
                            }
                            Column(horizontalAlignment = Alignment.End) {
                                Text((if (credito) "+" else "−") + Fmt.lps(m.monto), color = if (credito) Verde else Rojo, fontWeight = FontWeight.Bold)
                                Text("Saldo " + Fmt.lps(m.saldoResultante), style = MaterialTheme.typography.bodySmall)
                            }
                        }
                    }
                }
            }
        }
    }
}
