package hn.coopwallet.app.ui.auth

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.AccountBalanceWallet
import androidx.compose.material.icons.filled.Fingerprint
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import hn.coopwallet.app.data.api.UsuarioDto
import hn.coopwallet.app.ui.components.*

@Composable
private fun AuthScaffold(title: String, onBack: (() -> Unit)?, content: @Composable ColumnScope.() -> Unit) {
    Scaffold(topBar = { if (onBack != null) CoopTopBar(title, onBack) }) { pad ->
        Column(
            Modifier.padding(pad).fillMaxSize().verticalScroll(rememberScrollState()).padding(24.dp),
            verticalArrangement = Arrangement.spacedBy(14.dp),
            content = content
        )
    }
}

@Composable
fun LoginScreen(
    vm: AuthViewModel,
    onLoggedIn: (UsuarioDto) -> Unit,
    onRegister: () -> Unit,
    onForgot: () -> Unit,
    onNeedsVerification: () -> Unit
) {
    var email by remember { mutableStateOf("") }
    var password by remember { mutableStateOf("") }
    AuthScaffold("", null) {
        Spacer(Modifier.height(32.dp))
        Icon(Icons.Default.AccountBalanceWallet, null, Modifier.size(72.dp).align(Alignment.CenterHorizontally), tint = MaterialTheme.colorScheme.primary)
        Text("CoopWallet", style = MaterialTheme.typography.headlineLarge, fontWeight = FontWeight.Bold,
            modifier = Modifier.align(Alignment.CenterHorizontally), color = MaterialTheme.colorScheme.primary)
        Text("Cooperativa Mixta La Esperanza", modifier = Modifier.align(Alignment.CenterHorizontally))
        Spacer(Modifier.height(16.dp))
        Field(email, { email = it }, "Correo electrónico", keyboard = KeyboardType.Email)
        Field(password, { password = it }, "Contraseña", password = true)
        ErrorText(vm.state.error)
        InfoText(vm.state.info)
        PrimaryButton("Iniciar sesión", { vm.login(email, password, onLoggedIn, onNeedsVerification) }, loading = vm.state.loading)
        TextButton(onClick = onForgot, modifier = Modifier.align(Alignment.CenterHorizontally)) { Text("¿Olvidó su contraseña?") }
        HorizontalDivider()
        Text("¿Es socio y aún no tiene usuario?", modifier = Modifier.align(Alignment.CenterHorizontally))
        OutlinedButton(onClick = onRegister, modifier = Modifier.fillMaxWidth()) { Text("Registrarme") }
    }
}

@Composable
fun RegisterScreen(vm: AuthViewModel, onBack: () -> Unit, onCodeSent: () -> Unit) {
    var numero by remember { mutableStateOf("") }
    var identidad by remember { mutableStateOf("") }
    var email by remember { mutableStateOf("") }
    var pass by remember { mutableStateOf("") }
    var confirm by remember { mutableStateOf("") }
    AuthScaffold("Registro de socio", onBack) {
        Text("Vincule su usuario con su número de socio. Le enviaremos un código de verificación a su correo.")
        Field(numero, { numero = it.uppercase() }, "Número de socio", supporting = "Ej.: S-01004")
        Field(identidad, { identidad = it.filter(Char::isDigit).take(13) }, "Número de identidad", keyboard = KeyboardType.Number, supporting = "13 dígitos, sin guiones")
        Field(email, { email = it }, "Correo electrónico", keyboard = KeyboardType.Email)
        Field(pass, { pass = it }, "Contraseña", password = true, supporting = "Mínimo 8 caracteres, con mayúscula, minúscula y número")
        Field(confirm, { confirm = it }, "Confirmar contraseña", password = true)
        ErrorText(vm.state.error)
        PrimaryButton("Enviar código", { vm.register(numero, identidad, email, pass, confirm, onCodeSent) }, loading = vm.state.loading)
    }
}

@Composable
fun VerifyEmailScreen(vm: AuthViewModel, onBack: () -> Unit, onVerified: (UsuarioDto) -> Unit) {
    var code by remember { mutableStateOf("") }
    AuthScaffold("Verificar correo", onBack) {
        Text("Ingrese el código de 6 dígitos enviado a ${vm.pendingEmail}.")
        Field(code, { code = it.filter(Char::isDigit).take(6) }, "Código de verificación", keyboard = KeyboardType.NumberPassword)
        ErrorText(vm.state.error)
        InfoText(vm.state.info)
        PrimaryButton("Verificar", { vm.verify(code, onVerified) }, loading = vm.state.loading, enabled = code.length == 6)
        TextButton(onClick = { vm.resend() }) { Text("Reenviar código") }
    }
}

@Composable
fun ForgotPasswordScreen(vm: AuthViewModel, onBack: () -> Unit, onSent: () -> Unit) {
    var email by remember { mutableStateOf("") }
    AuthScaffold("Recuperar contraseña", onBack) {
        Text("Le enviaremos una clave temporal a su correo para crear una nueva contraseña. Esto también desbloquea su cuenta si fue bloqueada por intentos fallidos.")
        Field(email, { email = it }, "Correo electrónico", keyboard = KeyboardType.Email)
        ErrorText(vm.state.error)
        PrimaryButton("Enviar clave temporal", { vm.forgot(email, onSent) }, loading = vm.state.loading)
    }
}

@Composable
fun ResetPasswordScreen(vm: AuthViewModel, onBack: () -> Unit, onDone: () -> Unit) {
    var code by remember { mutableStateOf("") }
    var pass by remember { mutableStateOf("") }
    var confirm by remember { mutableStateOf("") }
    AuthScaffold("Nueva contraseña", onBack) {
        InfoText(vm.state.info)
        Field(code, { code = it.filter(Char::isDigit).take(6) }, "Clave temporal (6 dígitos)", keyboard = KeyboardType.NumberPassword)
        Field(pass, { pass = it }, "Nueva contraseña", password = true, supporting = "Mínimo 8 caracteres, con mayúscula, minúscula y número")
        Field(confirm, { confirm = it }, "Confirmar contraseña", password = true)
        ErrorText(vm.state.error)
        PrimaryButton("Guardar contraseña", { vm.reset(code, pass, confirm, onDone) }, loading = vm.state.loading)
    }
}

/** Pantalla de bloqueo: se muestra al abrir la app con sesión guardada y huella activada. */
@Composable
fun BiometricLockScreen(onUnlock: () -> Unit, onUsePassword: () -> Unit, error: String?) {
    Column(
        Modifier.fillMaxSize().padding(32.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.Center
    ) {
        Icon(Icons.Default.Fingerprint, null, Modifier.size(96.dp), tint = MaterialTheme.colorScheme.primary)
        Spacer(Modifier.height(16.dp))
        Text("CoopWallet está bloqueada", style = MaterialTheme.typography.titleLarge)
        Text("Use su huella digital para continuar.", textAlign = TextAlign.Center)
        Spacer(Modifier.height(8.dp))
        ErrorText(error)
        Spacer(Modifier.height(24.dp))
        PrimaryButton("Desbloquear con huella", onUnlock)
        TextButton(onClick = onUsePassword) { Text("Ingresar con contraseña") }
    }
}
