package hn.coopwallet.app

import android.Manifest
import android.os.Build
import android.os.Bundle
import androidx.activity.compose.setContent
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.material3.Surface
import androidx.compose.runtime.*
import androidx.fragment.app.FragmentActivity
import androidx.lifecycle.DefaultLifecycleObserver
import androidx.lifecycle.LifecycleOwner
import androidx.lifecycle.ProcessLifecycleOwner
import androidx.lifecycle.viewmodel.compose.viewModel
import androidx.navigation.NavHostController
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.rememberNavController
import hn.coopwallet.app.data.session.SessionEvents
import hn.coopwallet.app.ui.admin.AdminScreen
import hn.coopwallet.app.ui.admin.AdminViewModel
import hn.coopwallet.app.ui.auth.*
import hn.coopwallet.app.ui.home.*
import hn.coopwallet.app.ui.loans.LoanScreen
import hn.coopwallet.app.ui.loans.LoanViewModel
import hn.coopwallet.app.ui.officer.OfficerScreen
import hn.coopwallet.app.ui.officer.OfficerViewModel
import hn.coopwallet.app.ui.theme.CoopWalletTheme
import hn.coopwallet.app.ui.transfer.*
import hn.coopwallet.app.util.Biometric
import kotlinx.coroutines.launch

/** Rutas de navegación. La pantalla inicial depende del rol del usuario autenticado. */
object Routes {
    const val LOCK = "lock"
    const val LOGIN = "login"
    const val REGISTER = "register"
    const val VERIFY = "verify"
    const val FORGOT = "forgot"
    const val RESET = "reset"
    const val HOME = "home"
    const val MOVS = "movimientos/{id}/{titulo}"
    const val TRANSFER = "transferir"
    const val RECEIPT = "comprobante/{id}"
    const val LOANS = "prestamos"
    const val OFFICER = "oficial"
    const val ADMIN = "admin"

    fun homeFor(rol: String?) = when (rol) {
        "OficialCredito" -> OFFICER
        "Administrador" -> ADMIN
        else -> HOME
    }
}

class MainActivity : FragmentActivity() {
    private val repo by lazy { (application as CoopWalletApp).repository }
    /** Se vuelve a pedir la huella cuando la app regresa del segundo plano. */
    private var locked by mutableStateOf(false)

    private val notifPermission = registerForActivityResult(ActivityResultContracts.RequestPermission()) { }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        if (Build.VERSION.SDK_INT >= 33) notifPermission.launch(Manifest.permission.POST_NOTIFICATIONS)

        locked = repo.store.hasSession && repo.store.biometricEnabled
        ProcessLifecycleOwner.get().lifecycle.addObserver(object : DefaultLifecycleObserver {
            override fun onStop(owner: LifecycleOwner) {
                if (repo.store.hasSession && repo.store.biometricEnabled) locked = true
            }
        })

        setContent {
            CoopWalletTheme {
                Surface {
                    val nav = rememberNavController()
                    val scope = rememberCoroutineScope()
                    val start = when {
                        !repo.store.hasSession -> Routes.LOGIN
                        repo.store.biometricEnabled -> Routes.LOCK
                        else -> Routes.homeFor(repo.store.usuario?.rol)
                    }

                    fun goHome(rol: String?) = nav.navigate(Routes.homeFor(rol)) { popUpTo(0) { inclusive = true } }
                    fun goLogin() = nav.navigate(Routes.LOGIN) { popUpTo(0) { inclusive = true } }
                    val logout: () -> Unit = { scope.launch { repo.logout(); goLogin() } }

                    // Refresh token vencido o revocado → volver al login.
                    LaunchedEffect(Unit) { SessionEvents.expiredFlow.collect { goLogin() } }
                    // Volver al bloqueo biométrico al regresar del segundo plano.
                    LaunchedEffect(locked) {
                        if (locked && nav.currentDestination?.route !in listOf(Routes.LOCK, Routes.LOGIN, null))
                            nav.navigate(Routes.LOCK) { launchSingleTop = true }
                    }

                    AppNavHost(nav, start, ::goHome, ::goLogin, logout)
                }
            }
        }
    }

    @Composable
    private fun AppNavHost(
        nav: NavHostController, start: String,
        goHome: (String?) -> Unit, goLogin: () -> Unit, logout: () -> Unit
    ) {
        val authVm: AuthViewModel = viewModel { AuthViewModel(repo) }
        NavHost(nav, startDestination = start) {
            composable(Routes.LOCK) {
                var error by remember { mutableStateOf<String?>(null) }
                val unlock = {
                    Biometric.prompt(this@MainActivity,
                        onSuccess = { locked = false; if (!nav.popBackStack()) goHome(repo.store.usuario?.rol) },
                        onError = { error = it })
                }
                LaunchedEffect(Unit) { unlock() }
                BiometricLockScreen(onUnlock = unlock, onUsePassword = logout, error = error)
            }
            composable(Routes.LOGIN) {
                LoginScreen(authVm,
                    onLoggedIn = { u -> locked = false; goHome(u.rol) },
                    onRegister = { authVm.clearMessages(); nav.navigate(Routes.REGISTER) },
                    onForgot = { authVm.clearMessages(); nav.navigate(Routes.FORGOT) },
                    onNeedsVerification = { nav.navigate(Routes.VERIFY) })
            }
            composable(Routes.REGISTER) { RegisterScreen(authVm, { nav.popBackStack() }) { nav.navigate(Routes.VERIFY) } }
            composable(Routes.VERIFY) { VerifyEmailScreen(authVm, { nav.popBackStack() }) { u -> goHome(u.rol) } }
            composable(Routes.FORGOT) { ForgotPasswordScreen(authVm, { nav.popBackStack() }) { nav.navigate(Routes.RESET) } }
            composable(Routes.RESET) { ResetPasswordScreen(authVm, { nav.popBackStack() }) { goLogin() } }

            composable(Routes.HOME) {
                val vm: HomeViewModel = viewModel { HomeViewModel(repo) }
                var bio by remember { mutableStateOf(repo.store.biometricEnabled) }
                val disponible = remember { Biometric.isAvailable(this@MainActivity) }
                HomeScreen(vm, bio, disponible,
                    onToggleBiometric = { activar ->
                        if (activar) Biometric.prompt(this@MainActivity, "Activar desbloqueo con huella",
                            onSuccess = { repo.store.biometricEnabled = true; bio = true }, onError = {})
                        else { repo.store.biometricEnabled = false; bio = false }
                    },
                    onCuenta = { c -> nav.navigate("movimientos/${c.id}/" + android.net.Uri.encode("${hn.coopwallet.app.util.Fmt.tipoCuenta(c.tipo)} ${c.numero}")) },
                    onTransferir = { nav.navigate(Routes.TRANSFER) },
                    onPrestamos = { nav.navigate(Routes.LOANS) },
                    onLogout = logout)
            }
            composable(Routes.MOVS) { entry ->
                val vm: MovimientosViewModel = viewModel { MovimientosViewModel(repo) }
                MovimientosScreen(vm, entry.arguments?.getString("id")!!, entry.arguments?.getString("titulo") ?: "Movimientos",
                    onBack = { nav.popBackStack() }, onComprobante = { nav.navigate("comprobante/$it") })
            }
            composable(Routes.TRANSFER) {
                val vm: TransferViewModel = viewModel { TransferViewModel(repo) }
                TransferScreen(vm, onBack = { nav.popBackStack() }, onDone = { goHome("Socio") })
            }
            composable(Routes.RECEIPT) { entry ->
                val vm: ComprobanteViewModel = viewModel { ComprobanteViewModel(repo) }
                ComprobanteScreen(vm, entry.arguments?.getString("id")!!, onBack = { nav.popBackStack() })
            }
            composable(Routes.LOANS) {
                val vm: LoanViewModel = viewModel { LoanViewModel(repo) }
                LoanScreen(vm, onBack = { nav.popBackStack() })
            }
            composable(Routes.OFFICER) {
                val vm: OfficerViewModel = viewModel { OfficerViewModel(repo) }
                OfficerScreen(vm, onLogout = logout)
            }
            composable(Routes.ADMIN) {
                val vm: AdminViewModel = viewModel { AdminViewModel(repo) }
                AdminScreen(vm, onLogout = logout)
            }
        }
    }
}
