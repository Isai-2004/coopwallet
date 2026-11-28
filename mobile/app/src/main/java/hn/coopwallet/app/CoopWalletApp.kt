package hn.coopwallet.app

import android.app.Application
import android.app.NotificationChannel
import android.app.NotificationManager
import hn.coopwallet.app.data.CoopRepository
import hn.coopwallet.app.data.api.ApiClient
import hn.coopwallet.app.data.session.TokenStore
import hn.coopwallet.app.push.PushRegistrar

/** Punto de entrada: crea el repositorio (inyección de dependencias manual) y el canal de notificaciones. */
class CoopWalletApp : Application() {
    lateinit var repository: CoopRepository
        private set

    override fun onCreate() {
        super.onCreate()
        instance = this
        val store = TokenStore(this)
        repository = CoopRepository(ApiClient.create(store), store)

        val channel = NotificationChannel(CHANNEL_MOVIMIENTOS, "Movimientos", NotificationManager.IMPORTANCE_HIGH)
            .apply { description = "Transferencias enviadas, recibidas y préstamos" }
        getSystemService(NotificationManager::class.java).createNotificationChannel(channel)

        PushRegistrar.fetchToken(this)
    }

    companion object {
        const val CHANNEL_MOVIMIENTOS = "movimientos"
        lateinit var instance: CoopWalletApp
            private set
    }
}
