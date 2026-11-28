package hn.coopwallet.app.ui.theme

import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.Color

val Verde = Color(0xFF0B6E4F)
val VerdeClaro = Color(0xFFE3F2EC)
val Dorado = Color(0xFFF4B400)
val Rojo = Color(0xFFC62828)

private val Colors = lightColorScheme(
    primary = Verde,
    onPrimary = Color.White,
    primaryContainer = VerdeClaro,
    onPrimaryContainer = Color(0xFF00382A),
    secondary = Dorado,
    onSecondary = Color(0xFF3A2A00),
    error = Rojo,
    background = Color(0xFFF7F9F8),
    surface = Color.White
)

@Composable
fun CoopWalletTheme(content: @Composable () -> Unit) {
    MaterialTheme(colorScheme = Colors, content = content)
}
