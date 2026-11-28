package hn.coopwallet.app.data.api

import retrofit2.Response
import retrofit2.http.*

/** Endpoints de la API REST de CoopWallet. */
interface CoopWalletApi {
    // ---- Autenticación (públicos) ----
    @POST("api/auth/register") suspend fun register(@Body body: RegisterRequest): Response<ApiResponse<OtpEnviadoDto>>
    @POST("api/auth/verify-email") suspend fun verifyEmail(@Body body: VerifyEmailRequest): Response<ApiResponse<AuthResponse>>
    @POST("api/auth/resend-code") suspend fun resendCode(@Body body: EmailRequest): Response<ApiResponse<OtpEnviadoDto>>
    @POST("api/auth/login") suspend fun login(@Body body: LoginRequest): Response<ApiResponse<AuthResponse>>
    @POST("api/auth/forgot-password") suspend fun forgotPassword(@Body body: EmailRequest): Response<ApiResponse<OtpEnviadoDto>>
    @POST("api/auth/reset-password") suspend fun resetPassword(@Body body: ResetPasswordRequest): Response<ApiResponse<Any>>

    // ---- Sesión ----
    @POST("api/auth/logout") suspend fun logout(@Body body: RefreshRequest): Response<ApiResponse<Any>>
    @PUT("api/auth/device-token") suspend fun registerDevice(@Body body: DeviceTokenRequest): Response<ApiResponse<Any>>

    // ---- Socio ----
    @GET("api/cuentas") suspend fun cuentas(): Response<ApiResponse<List<CuentaDto>>>
    @GET("api/cuentas/{id}/movimientos") suspend fun movimientos(
        @Path("id") id: String, @Query("desde") desde: String?, @Query("hasta") hasta: String?,
        @Query("page") page: Int = 1, @Query("pageSize") pageSize: Int = 50
    ): Response<ApiResponse<PagedResult<MovimientoDto>>>

    @POST("api/transferencias/otp") suspend fun solicitarOtp(): Response<ApiResponse<OtpEnviadoDto>>
    @GET("api/transferencias/limite") suspend fun limite(): Response<ApiResponse<LimiteDiarioDto>>
    @GET("api/transferencias/destinatario/{numero}") suspend fun destinatario(@Path("numero") numero: String): Response<ApiResponse<DestinatarioDto>>
    @POST("api/transferencias") suspend fun transferir(
        @Header("Idempotency-Key") idempotencyKey: String, @Body body: CrearTransferenciaRequest
    ): Response<ApiResponse<TransferenciaDto>>
    @GET("api/transferencias/{id}") suspend fun transferencia(@Path("id") id: String): Response<ApiResponse<TransferenciaDto>>

    @POST("api/prestamos/simular") suspend fun simular(@Body body: SimularPrestamoRequest): Response<ApiResponse<SimulacionDto>>
    @POST("api/prestamos/solicitudes") suspend fun solicitar(@Body body: CrearSolicitudRequest): Response<ApiResponse<SolicitudDto>>
    @GET("api/prestamos/solicitudes") suspend fun solicitudes(
        @Query("estado") estado: String? = null, @Query("page") page: Int = 1, @Query("pageSize") pageSize: Int = 50
    ): Response<ApiResponse<PagedResult<SolicitudDto>>>

    // ---- Oficial de créditos ----
    @PATCH("api/prestamos/solicitudes/{id}") suspend fun resolver(
        @Path("id") id: String, @Body body: ResolverSolicitudRequest
    ): Response<ApiResponse<SolicitudDto>>

    // ---- Administrador ----
    @GET("api/admin/socios") suspend fun socios(
        @Query("q") q: String?, @Query("page") page: Int = 1, @Query("pageSize") pageSize: Int = 50
    ): Response<ApiResponse<PagedResult<SocioDto>>>
    @POST("api/admin/socios") suspend fun crearSocio(@Body body: CrearSocioRequest): Response<ApiResponse<SocioDto>>
    @PATCH("api/admin/socios/{id}/bloqueo") suspend fun bloqueo(@Path("id") id: String, @Body body: BloqueoRequest): Response<ApiResponse<SocioDto>>
    @GET("api/admin/transacciones") suspend fun transacciones(
        @Query("desde") desde: String?, @Query("hasta") hasta: String?, @Query("numeroSocio") numeroSocio: String?,
        @Query("page") page: Int = 1, @Query("pageSize") pageSize: Int = 100
    ): Response<ApiResponse<ReporteTransaccionesDto>>
}
