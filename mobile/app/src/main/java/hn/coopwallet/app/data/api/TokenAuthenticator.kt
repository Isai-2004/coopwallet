package hn.coopwallet.app.data.api

import com.google.gson.Gson
import com.google.gson.reflect.TypeToken
import hn.coopwallet.app.data.session.SessionEvents
import hn.coopwallet.app.data.session.TokenStore
import okhttp3.Authenticator
import okhttp3.MediaType.Companion.toMediaType
import okhttp3.OkHttpClient
import okhttp3.Request
import okhttp3.RequestBody.Companion.toRequestBody
import okhttp3.Response
import okhttp3.Route

/**
 * Cuando la API responde 401 (access token vencido), solicita un nuevo par de tokens con el refresh token
 * (rotativo) y reintenta la petición original una sola vez. Si el refresh falla, cierra la sesión.
 */
class TokenAuthenticator(
    private val store: TokenStore,
    private val baseUrl: String,
    private val refreshClient: OkHttpClient
) : Authenticator {
    private val gson = Gson()

    override fun authenticate(route: Route?, response: Response): Request? {
        if (AuthInterceptor.PUBLIC_PATHS.any { response.request.url.encodedPath.endsWith(it) }) return null
        if (responseCount(response) >= 2) return null

        synchronized(this) {
            val tokenUsado = response.request.header("Authorization")?.removePrefix("Bearer ")
            val actual = store.accessToken
            // Otro hilo ya renovó el token mientras esperábamos.
            if (actual != null && actual != tokenUsado) {
                return response.request.newBuilder().header("Authorization", "Bearer $actual").build()
            }

            val refresh = store.refreshToken ?: return null.also { SessionEvents.expired() }
            val body = gson.toJson(RefreshRequest(refresh)).toRequestBody("application/json".toMediaType())
            val req = Request.Builder().url(baseUrl + "api/auth/refresh").post(body).build()

            return try {
                refreshClient.newCall(req).execute().use { res ->
                    if (!res.isSuccessful) {
                        store.clear(); SessionEvents.expired(); return null
                    }
                    val type = object : TypeToken<ApiResponse<AuthResponse>>() {}.type
                    val parsed: ApiResponse<AuthResponse> = gson.fromJson(res.body!!.charStream(), type)
                    val auth = parsed.data ?: run { store.clear(); SessionEvents.expired(); return null }
                    store.save(auth)
                    response.request.newBuilder().header("Authorization", "Bearer ${auth.accessToken}").build()
                }
            } catch (e: Exception) {
                null
            }
        }
    }

    private fun responseCount(response: Response): Int {
        var r: Response? = response
        var count = 1
        while (r?.priorResponse != null) { count++; r = r.priorResponse }
        return count
    }
}
