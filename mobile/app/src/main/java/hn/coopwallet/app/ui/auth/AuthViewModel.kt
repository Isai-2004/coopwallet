package hn.coopwallet.app.ui.auth

import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import hn.coopwallet.app.data.CoopRepository
import hn.coopwallet.app.data.api.UsuarioDto
import kotlinx.coroutines.launch

data class FormState(val loading: Boolean = false, val error: String? = null, val info: String? = null)

/** ViewModel de autenticación: login, registro, verificación de correo y recuperación de contraseña. */
class AuthViewModel(private val repo: CoopRepository) : ViewModel() {
    var state by mutableStateOf(FormState())
        private set

    /** Correo con verificación / recuperación pendiente (se comparte entre pantallas). */
    var pendingEmail by mutableStateOf("")

    private fun launchForm(block: suspend () -> Unit) {
        state = FormState(loading = true)
        viewModelScope.launch { block() }
    }

    fun clearMessages() { state = FormState() }

    fun login(email: String, password: String, onSuccess: (UsuarioDto) -> Unit, onNeedsVerification: () -> Unit) {
        if (email.isBlank() || password.isBlank()) { state = FormState(error = "Ingrese correo y contraseña."); return }
        launchForm {
            repo.login(email, password)
                .onSuccess { state = FormState(); onSuccess(it.usuario) }
                .onFailure {
                    state = FormState(error = it.message)
                    if (it.message?.contains("verificar su correo") == true) { pendingEmail = email.trim(); onNeedsVerification() }
                }
        }
    }

    fun register(numeroSocio: String, identidad: String, email: String, password: String, confirm: String, onSent: () -> Unit) {
        if (password != confirm) { state = FormState(error = "Las contraseñas no coinciden."); return }
        launchForm {
            repo.register(numeroSocio, identidad, email, password)
                .onSuccess { pendingEmail = email.trim(); state = FormState(info = it.mensaje + " (" + it.emailEnmascarado + ")"); onSent() }
                .onFailure { state = FormState(error = it.message) }
        }
    }

    fun verify(code: String, onSuccess: (UsuarioDto) -> Unit) = launchForm {
        repo.verifyEmail(pendingEmail, code)
            .onSuccess { state = FormState(); onSuccess(it.usuario) }
            .onFailure { state = FormState(error = it.message) }
    }

    fun resend() = launchForm {
        repo.resendCode(pendingEmail)
            .onSuccess { state = FormState(info = "Código reenviado a ${it.emailEnmascarado}.") }
            .onFailure { state = FormState(error = it.message) }
    }

    fun forgot(email: String, onSent: () -> Unit) = launchForm {
        repo.forgotPassword(email)
            .onSuccess { pendingEmail = email.trim(); state = FormState(info = it.mensaje); onSent() }
            .onFailure { state = FormState(error = it.message) }
    }

    fun reset(code: String, password: String, confirm: String, onDone: () -> Unit) {
        if (password != confirm) { state = FormState(error = "Las contraseñas no coinciden."); return }
        launchForm {
            repo.resetPassword(pendingEmail, code, password)
                .onSuccess { state = FormState(info = "Contraseña actualizada. Inicie sesión."); onDone() }
                .onFailure { state = FormState(error = it.message) }
        }
    }
}
