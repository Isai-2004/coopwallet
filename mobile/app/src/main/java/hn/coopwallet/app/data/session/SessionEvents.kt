package hn.coopwallet.app.data.session

import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.SharedFlow

/** Bus de eventos de sesión: la UI escucha "expired" para volver al login. */
object SessionEvents {
    private val _expired = MutableSharedFlow<Unit>(extraBufferCapacity = 1)
    val expiredFlow: SharedFlow<Unit> = _expired
    fun expired() { _expired.tryEmit(Unit) }
}
