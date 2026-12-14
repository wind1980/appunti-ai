# MeNoter – regole di lavoro

MeNoter è l'app Android personale di Edoardo per registrare, trascrivere (whisper.cpp sul telefono) e
lavorare le note con Claude. Tutta la parte AI passa dall'app Claude con il suo account **Claude Pro**:
niente API, niente server, niente pacchetti di minuti.

Il progetto viene modificato da **più chat e da più PC**. L'unico punto comune è questo repository
(`wind1980/appunti-ai`). Per non creare versioni parallele valgono queste regole.

## Struttura
- `app/`: app Android (Kotlin). Workflow "Compila APK": release `build-N`, link `releases/latest`.
- `windows/MeNoter.Windows/`: app Windows (C# .NET 8, WPF) per registrare le chiamate del PC.
  Workflow "Compila MeNoter Windows": release fissa `windows`, link
  `https://github.com/wind1980/appunti-ai/releases/download/windows/MeNoter-Windows.zip`.
  Versione nel tag `<Version>` del file `.csproj`. Le modifiche solo a `windows/` non producono un APK.
- I comandi per Claude sono gli stessi nelle due app: se ne cambi uno (Android `data/Prefs.kt`,
  Windows `Core/ClaudeBridge.cs`) aggiorna anche l'altro.

## Dispositivi e configurazioni

Ogni configurazione fatta (o da fare) sui dispositivi va annotata qui, con le istruzioni per rifarla:
serve se si cambia dispositivo, si reinstalla o ci lavora un'altra persona o AI. **Aggiornare questa
sezione ogni volta che si fa o si scopre una configurazione nuova** (richiesta di Edoardo, 15/12/2026).
"Da verificare" = non risulta se è già stato fatto: chiederlo a Edoardo e aggiornare lo stato.

- **Telefono Android con HyperOS/MIUI (Xiaomi, POCO, Redmi)**: i percorsi delle impostazioni qui sotto
  sono quelli di HyperOS; su altri Android i nomi delle voci possono cambiare.
- **Comandi ADB**: sul telefono Impostazioni → Info telefono → tocca 7 volte *Versione HyperOS/OS* per
  attivare le Opzioni sviluppatore → Opzioni sviluppatore → *Debug USB* attivo; sul PC installare le
  *Android SDK Platform Tools*, collegare il telefono via USB, accettare l'impronta del PC sul telefono e
  controllare con `adb devices` che compaia.
- **PC Windows 10/11** per MeNoter Windows (registrazione delle call): la configurazione va rifatta su ogni PC.

| Configurazione (Android) | Stato | Come si fa |
|---|---|---|
| App Claude installata e con accesso all'account Pro | Da verificare (necessaria) | Play Store → Claude → accesso con un account Claude Pro. Tutta l'AI passa da lì. |
| Microfono e notifiche | Da verificare | Chiesti al primo avvio; altrimenti Impostazioni → App → MeNoter → Autorizzazioni. |
| Servizio di accessibilità "MeNoter – registrazione delle chiamate" | Da verificare (serve per registrare durante le chiamate) | Impostazioni → Accessibilità → MeNoter → attiva. Se l'interruttore è grigio: Impostazioni → App → MeNoter → ⋮ → *Consenti impostazioni con limitazioni*. Se su HyperOS la voce non c'è: `adb shell settings put secure enabled_accessibility_services <servizio>` va usato con cautela perché **sostituisce** l'elenco dei servizi attivi (prima leggerlo con `adb shell settings get secure enabled_accessibility_services` e aggiungere quello di MeNoter in coda, separato da `:`). |
| Batteria senza restrizioni, Avvio automatico, lucchetto nelle app recenti | Da verificare (consigliato, HyperOS) | Impostazioni → App → MeNoter → Risparmio batteria → *Nessuna restrizione*; *Avvio automatico* attivo; nelle app recenti tenere premuto MeNoter → lucchetto. MeNoter lo segnala con «Togli le restrizioni». |
| Modello di trascrizione (whisper) e core | Da verificare | MeNoter → Impostazioni → Trascrizione: scaricare il modello e usare il numero di core consigliato. |

| Configurazione (Windows) | Stato | Come si fa |
|---|---|---|
| Avvio non firmato | Da fare a ogni PC | Primo avvio di `MeNoter.exe`: "PC protetto da Windows" → *Ulteriori informazioni* → *Esegui comunque*. |
| Microfono e uscita audio | Da verificare | MeNoter → scegliere microfono e uscita da registrare; con auricolari BT scegliere "Auricolare/Hands-Free" in entrambi; *Prova audio*. |
| Cartella delle note | Da verificare | Predefinita `OneDrive\MeNoter` (o Documenti\MeNoter), da Impostazioni. |
| Modello whisper | Da verificare | Scaricato una volta (Base, Small o Medium) dalle Impostazioni. |
| App Claude per desktop | Da verificare (consigliata) | Con l'app desktop MeNoter incolla da sola la richiesta ("Incolla da sola la richiesta" nelle Impostazioni). |

## Prima di iniziare
1. Scarica sempre l'ultima versione di `main` (`git pull` o un clone nuovo) prima di toccare qualsiasi file.
2. Leggi il README e l'ultimo commit di `main` per sapere a che versione è arrivata l'app.
3. Controlla se esistono rami o pull request aperti (`git ls-remote origin`): se ce n'è uno,
   va unito a `main` o chiuso prima di lavorare sugli stessi file (chiedi a Edoardo).

## Durante il lavoro
- **Esiste una sola versione dell'app: quella su `main`.** Ogni sviluppo, da qualsiasi chat o PC,
  parte dall'ultimo `main` e torna su `main`. Niente versioni parallele, niente anteprime separate.
- Per verificare che compili prima di pubblicare si può usare un ramo temporaneo
  (avvio manuale del workflow "Compila APK" su quel ramo: compila ma non pubblica). Appena la
  build è verde il ramo si unisce a `main` (push diretto o pull request) e si elimina.
- **Numeri di versione**: prima di assegnarne uno nuovo controlla `versionCode` e `versionName`
  in `app/build.gradle.kts` su `main` e usa il successivo. `versionCode` deve sempre crescere,
  altrimenti il telefono rifiuta l'aggiornamento.
- **Database (Room)**: prima di cambiare tabelle controlla la `version` attuale in
  `data/Database.kt` su `main` e aggiungi una migrazione dalla versione precedente.
  Mai riusare un numero di versione già usato: le note di Edoardo devono sopravvivere a ogni aggiornamento.
- Qui non si può compilare (gli strumenti Android sono bloccati): la verifica è la build di
  GitHub Actions. Dopo ogni push controlla che sia verde.

## Alla fine
- Fai subito commit e push su GitHub: niente modifiche lasciate solo sul PC o in una chat.
- Aggiorna il README con le novità della versione.
- Se hai fatto o scoperto configurazioni sui dispositivi, aggiorna la sezione **Dispositivi e configurazioni**.
- Ogni push su `main` pubblica una nuova release: è quella che Edoardo scarica dal link solito
  (`https://github.com/wind1980/appunti-ai/releases/latest`). Per modifiche che non cambiano
  l'app (README, questo file) aggiungi `[skip ci]` al messaggio di commit.
- Scrivi le risposte e il testo dell'app in italiano.
