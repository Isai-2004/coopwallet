package hn.coopwallet.app.data.session

import android.content.Context
import android.content.SharedPreferences
import androidx.security.crypto.EncryptedSharedPreferences
import androidx.security.crypto.MasterKey
import hn.coopwallet.app.data.api.AuthResponse
import hn.coopwallet.app.data.api.UsuarioDto
import com.google.gson.Gson

/**
 * Almacena los tokens cifrados con AES-256 (EncryptedSharedPreferences + Android Keystore).
 * Nunca se guardan en texto plano.
 */
class TokenStore(context: Context) {
    private val gson = Gson()
    private val prefs: SharedPreferences = EncryptedSharedPreferences.create(
        context,
        "coopwallet_secure",
        MasterKey.Builder(context).setKeyScheme(MasterKey.KeyScheme.AES256_GCM).build(),
        EncryptedSharedPreferences.PrefKeyEncryptionScheme.AES256_SIV,
        EncryptedSharedPreferences.PrefValueEncryptionScheme.AES256_GCM
    )

    val accessToken: String? get() = prefs.getString(KEY_ACCESS, null)
    val refreshToken: String? get() = prefs.getString(KEY_REFRESH, null)
    val usuario: UsuarioDto? get() = prefs.getString(KEY_USER, null)?.let { gson.fromJson(it, UsuarioDto::class.java) }
    val hasSession: Boolean get() = refreshToken != null

    var biometricEnabled: Boolean
        get() = prefs.getBoolean(KEY_BIO, false)
        set(value) = prefs.edit().putBoolean(KEY_BIO, value).apply()

    var pendingFcmToken: String?
        get() = prefs.getString(KEY_FCM, null)
        set(value) = prefs.edit().putString(KEY_FCM, value).apply()

    @Synchronized
    fun save(auth: AuthResponse) {
        prefs.edit()
            .putString(KEY_ACCESS, auth.accessToken)
            .putString(KEY_REFRESH, auth.refreshToken)
            .putString(KEY_USER, gson.toJson(auth.usuario))
            .apply()
    }

    @Synchronized
    fun clear() {
        prefs.edit().remove(KEY_ACCESS).remove(KEY_REFRESH).remove(KEY_USER).apply()
    }

    private companion object {
        const val KEY_ACCESS = "access_token"
        const val KEY_REFRESH = "refresh_token"
        const val KEY_USER = "usuario"
        const val KEY_BIO = "biometric_enabled"
        const val KEY_FCM = "fcm_token"
    }
}
