package hn.coopwallet.app.util

import java.text.NumberFormat
import java.time.Instant
import java.time.LocalDate
import java.time.ZoneId
import java.time.format.DateTimeFormatter
import java.util.Locale

object Fmt {
    private val locale = Locale.Builder().setLanguage("es").setRegion("HN").build()
    private val zona: ZoneId = ZoneId.of("America/Tegucigalpa")
    private val fechaHora = DateTimeFormatter.ofPattern("dd/MM/yyyy hh:mm a", locale)
    private val fecha = DateTimeFormatter.ofPattern("dd/MM/yyyy", locale)
    val iso: DateTimeFormatter = DateTimeFormatter.ISO_LOCAL_DATE

    fun lps(v: Double): String = "L " + NumberFormat.getNumberInstance(locale).apply {
        minimumFractionDigits = 2; maximumFractionDigits = 2
    }.format(v)

    private fun parse(s: String): Instant = runCatching { Instant.parse(s) }
        .getOrElse { Instant.parse(if (s.endsWith("Z")) s else s + "Z") }

    fun fechaHora(s: String): String = runCatching { fechaHora.format(parse(s).atZone(zona)) }.getOrDefault(s)
    fun fecha(s: String): String = runCatching { fecha.format(parse(s).atZone(zona)) }.getOrDefault(s)
    fun fecha(d: LocalDate): String = fecha.format(d)

    fun tipoCuenta(t: String) = when (t) {
        "AhorroVista" -> "Ahorro a la vista"
        "Aportaciones" -> "Aportaciones"
        else -> t
    }

    fun rol(r: String) = when (r) {
        "OficialCredito" -> "Oficial de créditos"
        "Administrador" -> "Administrador"
        else -> "Socio"
    }

    fun porcentaje(t: Double) = "%.0f %%".format(t * 100)
}
