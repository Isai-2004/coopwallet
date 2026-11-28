package hn.coopwallet.app.data.api

import hn.coopwallet.app.data.session.TokenStore
import okhttp3.Interceptor
import okhttp3.Response

/** Adjunta "Authorization: Bearer <access token>" a todas las peticiones excepto las de autenticación pública. */
class AuthInterceptor(private val store: TokenStore) : Interceptor {
    override fun intercept(chain: Interceptor.Chain): Response {
        val request = chain.request()
        val path = request.url.encodedPath
        val publico = PUBLIC_PATHS.any { path.endsWith(it) }
        val token = store.accessToken
        if (publico || token == null) return chain.proceed(request)
        return chain.proceed(request.newBuilder().header("Authorization", "Bearer $token").build())
    }

    companion object {
        val PUBLIC_PATHS = listOf(
            "auth/login", "auth/register", "auth/verify-email", "auth/resend-code",
            "auth/refresh", "auth/forgot-password", "auth/reset-password"
        )
    }
}
