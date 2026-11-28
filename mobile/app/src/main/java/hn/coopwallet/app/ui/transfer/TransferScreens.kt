package hn.coopwallet.app.ui.transfer

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.CheckCircle
import androidx.compose.material.icons.filled.PictureAsPdf
import androidx.compose.material.icons.filled.Share
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.unit.dp
import hn.coopwallet.app.data.api.TransferenciaDto
import hn.coopwallet.app.push.Notifier
import hn.coopwallet.app.ui.components.*
import hn.coopwallet.app.ui.theme.Verde
import hn.coopwallet.app.util.Fmt
import hn.coopwallet.app.util.PdfReceipt

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun TransferScreen(vm: TransferViewModel, onBack: () -> Unit, onDone: () -> Unit) {
    val context = LocalContext.current
    LaunchedEffect(Unit) { vm.init() }
    Scaffold(topBar = { CoopTopBar("Transferir a otro socio", if (vm.paso == Paso.Otp) vm::volverAFormulario else onBack) }) { pad ->
        Column(
            Modifier.padding(pad).fillMaxSize().verticalScroll(rememberScrollState()).padding(20.dp),
            verticalArrangement = Arrangement.spacedBy(14.dp)
        ) {
            when (vm.paso) {
                Paso.Formulario -> {
                    vm.limite?.let {
                        AssistChip(onClick = {}, label = { Text("Disponible hoy: ${Fmt.lps(it.disponible)} de ${Fmt.lps(it.limite)}") })
                    }
                    var expanded by remember { mutableStateOf(false) }
                    ExposedDropdownMenuBox(expanded = expanded, onExpandedChange = { expanded = it }) {
                        OutlinedTextField(
                            value = vm.origen?.let { "${it.numero} · ${Fmt.lps(it.saldo)}" } ?: "",
                            onValueChange = {}, readOnly = true, label = { Text("Cuenta de origen") },
                            trailingIcon = { ExposedDropdownMenuDefaults.TrailingIcon(expanded) },
                            modifier = Modifier.menuAnchor(MenuAnchorType.PrimaryNotEditable).fillMaxWidth()
                        )
                        ExposedDropdownMenu(expanded = expanded, onDismissRequest = { expanded = false }) {
                            vm.cuentas.forEach { c ->
                                DropdownMenuItem(text = { Text("${c.numero} · ${Fmt.lps(c.saldo)}") }, onClick = { vm.origen = c; expanded = false })
                            }
                        }
                    }
                    Field(vm.destino, { vm.destino = it.filter(Char::isDigit).take(12); vm.buscarDestinatario() },
                        "Cuenta destino (ahorro)", keyboard = KeyboardType.Number,
                        supporting = vm.destinatario?.let { "Titular: ${it.nombreTitular}" })
                    Field(vm.monto, { vm.monto = it.filter { ch -> ch.isDigit() || ch == '.' } }, "Monto (L)", keyboard = KeyboardType.Decimal)
                    Field(vm.descripcion, { vm.descripcion = it.take(140) }, "Descripción (opcional)")
                    ErrorText(vm.error)
                    PrimaryButton("Continuar", vm::continuar, loading = vm.loading)
                    Text("Transferencias sin costo entre socios. Límite diario L 10,000.00.", style = MaterialTheme.typography.bodySmall)
                }

                Paso.Otp -> {
                    var codigo by remember { mutableStateOf("") }
                    Text("Confirme la transferencia", style = MaterialTheme.typography.titleLarge)
                    Card { Column(Modifier.padding(16.dp).fillMaxWidth(), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                        Text("Monto: ${Fmt.lps(vm.monto.toDoubleOrNull() ?: 0.0)}", fontWeight = FontWeight.Bold)
                        Text("Desde: ${vm.origen?.numero}")
                        Text("Hacia: ${vm.destino} · ${vm.destinatario?.nombreTitular ?: ""}")
                    } }
                    InfoText(vm.otpInfo)
                    Field(codigo, { codigo = it.filter(Char::isDigit).take(6) }, "Código OTP", keyboard = KeyboardType.NumberPassword)
                    ErrorText(vm.error)
                    PrimaryButton("Confirmar transferencia", {
                        vm.confirmar(codigo) { t ->
                            // Notificación local inmediata (además del push FCM enviado por la API).
                            Notifier.show(context, "Transferencia enviada", "Enviaste ${Fmt.lps(t.monto)} a la cuenta ${t.cuentaDestino}.")
                        }
                    }, loading = vm.loading, enabled = codigo.length == 6)
                    TextButton(onClick = vm::reenviarOtp) { Text("Reenviar código") }
                }

                Paso.Exito -> vm.resultado?.let { ReceiptContent(it, onDone) }
            }
        }
    }
}

@Composable
fun ComprobanteScreen(vm: ComprobanteViewModel, id: String, onBack: () -> Unit) {
    LaunchedEffect(id) { vm.load(id) }
    Scaffold(topBar = { CoopTopBar("Comprobante", onBack) }) { pad ->
        Column(Modifier.padding(pad).fillMaxSize().verticalScroll(rememberScrollState()).padding(20.dp),
            verticalArrangement = Arrangement.spacedBy(14.dp)) {
            ErrorText(vm.error)
            val d = vm.data
            if (d != null) ReceiptContent(d, null) else if (vm.error == null) Loading()
        }
    }
}

@Composable
private fun ReceiptContent(t: TransferenciaDto, onDone: (() -> Unit)?) {
    val context = LocalContext.current
    Column(horizontalAlignment = Alignment.CenterHorizontally, verticalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
        Icon(Icons.Default.CheckCircle, null, tint = Verde, modifier = Modifier.size(72.dp))
        Text("Transferencia realizada", style = MaterialTheme.typography.titleLarge)
        Text(Fmt.lps(t.monto), style = MaterialTheme.typography.headlineMedium, fontWeight = FontWeight.Bold, color = Verde)
    }
    Card { Column(Modifier.padding(16.dp).fillMaxWidth(), verticalArrangement = Arrangement.spacedBy(6.dp)) {
        Row2("Referencia", t.referencia)
        Row2("Fecha", Fmt.fechaHora(t.fecha))
        Row2("Origen", "${t.cuentaOrigen}\n${t.nombreOrigen}")
        Row2("Destino", "${t.cuentaDestino}\n${t.nombreDestino}")
        t.descripcion?.let { Row2("Descripción", it) }
    } }
    Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
        OutlinedButton(onClick = { PdfReceipt.open(context, PdfReceipt.create(context, t)) }, modifier = Modifier.weight(1f)) {
            Icon(Icons.Default.PictureAsPdf, null); Spacer(Modifier.width(6.dp)); Text("Ver PDF")
        }
        OutlinedButton(onClick = { PdfReceipt.share(context, PdfReceipt.create(context, t)) }, modifier = Modifier.weight(1f)) {
            Icon(Icons.Default.Share, null); Spacer(Modifier.width(6.dp)); Text("Compartir")
        }
    }
    if (onDone != null) PrimaryButton("Volver al inicio", onDone)
}

@Composable
private fun Row2(k: String, v: String) {
    Row { Text(k, Modifier.width(110.dp), color = MaterialTheme.colorScheme.onSurfaceVariant); Text(v, fontWeight = FontWeight.Medium) }
}
