package it.edoardo.appunti.audio

import android.annotation.SuppressLint
import android.content.Context
import android.content.Intent
import android.net.Uri
import android.os.Build
import android.os.PowerManager
import android.provider.Settings

/**
 * Risparmio energetico: su molti telefoni (soprattutto Xiaomi/POCO con HyperOS) a schermo spento
 * Android può sospendere le app anche mentre registrano. Con "nessuna restrizione" non succede.
 */
object PowerHelper {

    fun unrestricted(context: Context): Boolean =
        context.getSystemService(PowerManager::class.java).isIgnoringBatteryOptimizations(context.packageName)

    /** Chiede ad Android di togliere le restrizioni della batteria per MeNoter (una finestra di conferma). */
    @SuppressLint("BatteryLife")
    fun requestUnrestricted(context: Context) {
        val direct = Intent(Settings.ACTION_REQUEST_IGNORE_BATTERY_OPTIMIZATIONS, Uri.parse("package:${context.packageName}"))
            .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
        try {
            context.startActivity(direct)
        } catch (e: Exception) {
            context.startActivity(Intent(Settings.ACTION_IGNORE_BATTERY_OPTIMIZATION_SETTINGS).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK))
        }
    }

    val isXiaomi: Boolean
        get() = Build.MANUFACTURER.lowercase().let { it.contains("xiaomi") || it.contains("redmi") || it.contains("poco") }

    /** Passi da fare a mano sui telefoni Xiaomi/POCO (HyperOS/MIUI), che hanno restrizioni in più. */
    const val XIAOMI_TIPS =
        "Sui telefoni Xiaomi/POCO serve anche:\n" +
            "• Impostazioni › App › MeNoter › Risparmio batteria › «Nessuna restrizione»\n" +
            "• Impostazioni › App › MeNoter › «Avvio automatico» attivo\n" +
            "• Nelle app recenti tieni premuta MeNoter › icona del lucchetto (così non viene chiusa)"
}
