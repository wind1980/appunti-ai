package it.edoardo.appunti.audio

import android.content.Context
import android.os.Build
import android.os.PowerManager
import java.io.File
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

/**
 * Diario di una registrazione, in un file accanto all'audio (stesso nome, estensione .log).
 * Serve a sapere se a schermo spento la registrazione si è fermata davvero: annota schermo spento/acceso,
 * le volte in cui il telefono ha sospeso MeNoter, i tratti in cui il microfono non ha dato audio
 * (che nel file diventano silenzio) e i riavvii del microfono.
 */
class RecDiagnostics(private val file: File) {

    private val fmt = SimpleDateFormat("HH:mm:ss", Locale.ITALIAN)
    private val lock = Any()

    /** Secondi di audio riempiti con silenzio perché il microfono non dava dati. */
    var paddedMs = 0L
        private set

    /** Volte in cui MeNoter è stata sospesa dal telefono (più di 3 s senza poter lavorare). */
    var freezes = 0
        private set

    var longestFreezeMs = 0L
        private set

    var reopens = 0
        private set

    fun log(text: String) = synchronized(lock) {
        try {
            file.appendText("${fmt.format(Date())}  $text\n")
        } catch (_: Exception) {
            // Il diario non deve mai fermare la registrazione.
        }
    }

    fun start(context: Context) {
        val pm = context.getSystemService(PowerManager::class.java)
        log(
            "Inizio registrazione · ${Build.MANUFACTURER} ${Build.MODEL} · Android ${Build.VERSION.RELEASE} · " +
                "risparmio energetico per MeNoter: " +
                (if (pm.isIgnoringBatteryOptimizations(context.packageName)) "nessuna restrizione" else "ATTIVO (può fermare la registrazione)") +
                " · modalità risparmio batteria del telefono: ${if (pm.isPowerSaveMode) "attiva" else "spenta"}"
        )
    }

    fun padded(ms: Long, reason: String) {
        if (ms < 300) return
        paddedMs += ms
        log("Microfono senza dati per ${seconds(ms)}: riempito con silenzio ($reason)")
    }

    fun freeze(ms: Long) {
        freezes++
        longestFreezeMs = maxOf(longestFreezeMs, ms)
        log("⚠ MeNoter è stata sospesa dal telefono per ${seconds(ms)}")
    }

    fun reopen(reason: String) {
        reopens++
        log("Microfono riaperto: $reason")
    }

    fun end(durationMs: Long) {
        log(
            "Fine registrazione · durata ${seconds(durationMs)} · silenzio inserito ${seconds(paddedMs)} · " +
                "sospensioni $freezes (la più lunga ${seconds(longestFreezeMs)}) · riaperture del microfono $reopens"
        )
    }

    companion object {
        fun forAudio(audio: File) = File(audio.parentFile, audio.nameWithoutExtension + ".log")

        fun seconds(ms: Long): String {
            val s = ms / 1000
            return if (s >= 60) "${s / 60} min ${s % 60} s" else "${"%.1f".format(Locale.ITALIAN, ms / 1000.0)} s"
        }

        /** Riassunto per la nota: se e quanto si è fermata la registrazione. */
        fun summary(log: String): String {
            val end = log.lines().lastOrNull { it.contains("Fine registrazione") }
            val freezes = log.lines().count { it.contains("sospesa dal telefono") }
            val gaps = log.lines().count { it.contains("Microfono senza dati") }
            val battery = log.lines().firstOrNull()?.contains("ATTIVO") == true
            return buildString {
                if (freezes == 0 && gaps == 0) append("✓ Registrazione continua: nessuna interruzione trovata.")
                else append("⚠ La registrazione ha avuto $freezes sospensioni e $gaps tratti senza audio (riempiti con silenzio): in quei punti non è stato registrato niente.")
                if (battery) append("\n\nIl risparmio energetico di Android era attivo per MeNoter: è la causa più probabile. Toglilo da Impostazioni › Registrazione a schermo spento.")
                end?.let { append("\n\n").append(it.substringAfter("  ")) }
            }
        }
    }
}
