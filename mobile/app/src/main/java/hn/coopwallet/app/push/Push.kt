package hn.coopwallet.app.push

import android.Manifest
import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import androidx.core.app.NotificationCompat
import androidx.core.app.NotificationManagerCompat
import androidx.core.content.ContextCompat
import com.google.firebase.FirebaseApp
import com.google.firebase.messaging.FirebaseMessaging
import com.google.firebase.messaging.FirebaseMessagingService
import com.google.firebase.messaging.RemoteMessage
import hn.coopwallet.app.CoopWalletApp
import hn.coopwallet.app.MainActivity
import hn.coopwallet.app.R
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch

/** Recibe las notificaciones push de Firebase Cloud Messaging enviadas por la API en cada movimiento. */
class CoopMessagingService : FirebaseMessagingService() {
    override fun onNewToken(token: String) {
        PushRegistrar.onToken(token)
    }

    override fun onMessageReceived(message: RemoteMessage) {
        val title = message.notification?.title ?: message.data["title"] ?: "CoopWallet"
        val body = message.notification?.body ?: message.data["body"] ?: ""
        Notifier.show(this, title, body)
    }
}

object PushRegistrar {
    /** Obtiene el token FCM si Firebase está configurado (google-services.json). Si no, la app sigue funcionando. */
    fun fetchToken(context: Context) {
        try {
            if (FirebaseApp.getApps(context).isEmpty()) return
            FirebaseMessaging.getInstance().token.addOnSuccessListener { onToken(it) }
        } catch (_: Exception) { }
    }

    fun onToken(token: String) {
        val repo = CoopWalletApp.instance.repository
        repo.store.pendingFcmToken = token
        if (repo.store.hasSession) {
            CoroutineScope(Dispatchers.IO).launch { repo.registerDevice(token) }
        }
    }
}

object Notifier {
    private var nextId = 1000

    @android.annotation.SuppressLint("MissingPermission")
    fun show(context: Context, title: String, body: String) {
        if (ContextCompat.checkSelfPermission(context, Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED
            && android.os.Build.VERSION.SDK_INT >= 33) return
        val intent = PendingIntent.getActivity(
            context, 0, Intent(context, MainActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP),
            PendingIntent.FLAG_IMMUTABLE
        )
        val n = NotificationCompat.Builder(context, CoopWalletApp.CHANNEL_MOVIMIENTOS)
            .setSmallIcon(R.drawable.ic_notification)
            .setContentTitle(title)
            .setContentText(body)
            .setStyle(NotificationCompat.BigTextStyle().bigText(body))
            .setAutoCancel(true)
            .setContentIntent(intent)
            .setPriority(NotificationCompat.PRIORITY_HIGH)
            .build()
        NotificationManagerCompat.from(context).notify(nextId++, n)
    }
}
