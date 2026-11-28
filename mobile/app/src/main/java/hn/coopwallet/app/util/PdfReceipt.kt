package hn.coopwallet.app.util

import android.content.Context
import android.content.Intent
import android.graphics.Color
import android.graphics.Paint
import android.graphics.Typeface
import android.graphics.pdf.PdfDocument
import androidx.core.content.FileProvider
import hn.coopwallet.app.data.api.TransferenciaDto
import java.io.File

/** Genera el comprobante de transferencia en PDF con la API nativa PdfDocument y permite compartirlo. */
object PdfReceipt {

    fun create(context: Context, t: TransferenciaDto): File {
        val doc = PdfDocument()
        val page = doc.startPage(PdfDocument.PageInfo.Builder(595, 842, 1).create()) // A4 en puntos
        val c = page.canvas
        val verde = Color.rgb(11, 110, 79)

        val header = Paint().apply { color = verde }
        c.drawRect(0f, 0f, 595f, 120f, header)

        val titulo = Paint().apply { color = Color.WHITE; textSize = 24f; typeface = Typeface.DEFAULT_BOLD; isAntiAlias = true }
        val sub = Paint().apply { color = Color.WHITE; textSize = 13f; isAntiAlias = true }
        c.drawText("Cooperativa Mixta La Esperanza", 40f, 55f, titulo)
        c.drawText("CoopWallet · Comprobante de transferencia", 40f, 85f, sub)

        val label = Paint().apply { color = Color.DKGRAY; textSize = 12f; isAntiAlias = true }
        val value = Paint().apply { color = Color.BLACK; textSize = 15f; typeface = Typeface.DEFAULT_BOLD; isAntiAlias = true }
        val montoP = Paint().apply { color = verde; textSize = 34f; typeface = Typeface.DEFAULT_BOLD; isAntiAlias = true }

        var y = 175f
        c.drawText("Monto transferido", 40f, y, label); y += 40
        c.drawText(Fmt.lps(t.monto), 40f, y, montoP); y += 45

        val filas = listOf(
            "Referencia" to t.referencia,
            "Fecha y hora" to Fmt.fechaHora(t.fecha),
            "Cuenta origen" to "${t.cuentaOrigen} · ${t.nombreOrigen}",
            "Cuenta destino" to "${t.cuentaDestino} · ${t.nombreDestino}",
            "Descripción" to (t.descripcion?.ifBlank { "—" } ?: "—"),
            "Costo de la transferencia" to "L 0.00",
            "Estado" to "Completada"
        )
        val linea = Paint().apply { color = Color.LTGRAY; strokeWidth = 1f }
        for ((k, v) in filas) {
            c.drawText(k, 40f, y, label); y += 20
            c.drawText(v, 40f, y, value); y += 14
            c.drawLine(40f, y, 555f, y, linea); y += 26
        }

        val pie = Paint().apply { color = Color.GRAY; textSize = 10f; isAntiAlias = true }
        c.drawText("Comprobante generado electrónicamente. Verifique la referencia con la cooperativa ante cualquier duda.", 40f, 800f, pie)

        doc.finishPage(page)
        val dir = File(context.cacheDir, "comprobantes").apply { mkdirs() }
        val file = File(dir, "Comprobante-${t.referencia}.pdf")
        file.outputStream().use { doc.writeTo(it) }
        doc.close()
        return file
    }

    fun share(context: Context, file: File) {
        val uri = FileProvider.getUriForFile(context, "${context.packageName}.fileprovider", file)
        val intent = Intent(Intent.ACTION_SEND).apply {
            type = "application/pdf"
            putExtra(Intent.EXTRA_STREAM, uri)
            addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
        }
        context.startActivity(Intent.createChooser(intent, "Compartir comprobante").addFlags(Intent.FLAG_ACTIVITY_NEW_TASK))
    }

    fun open(context: Context, file: File) {
        val uri = FileProvider.getUriForFile(context, "${context.packageName}.fileprovider", file)
        val intent = Intent(Intent.ACTION_VIEW).apply {
            setDataAndType(uri, "application/pdf")
            addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION or Intent.FLAG_ACTIVITY_NEW_TASK)
        }
        runCatching { context.startActivity(intent) }.onFailure { share(context, file) }
    }
}
