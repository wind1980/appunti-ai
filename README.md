# MeNoter – versione 0.13 (Android) · 0.10 (Windows)

App Android personale: registra o importa un audio, lo trascrive **sul telefono** con whisper.cpp e manda la trascrizione all'app **Claude** (piano Pro) per riassunti, traduzioni, mappe e domande. Nessun server, nessuna API, l'audio non esce dal telefono.

## MeNoter per Windows – registrare le chiamate

**Novità della 0.10 (Windows) – trascrizione che si può riprendere**
- La trascrizione procede a **blocchi di circa 2 minuti**, tutte e due le voci insieme: dopo ogni blocco il
  lavoro è salvato (`trascrizione-parziale.json`) e il testo fatto fin lì è già in `trascrizione.txt`,
  con un avviso in cima. Se si interrompe (annullata, app chiusa, PC spento, errore) la parte fatta resta.
- **«Riprendi trascrizione (da mm:ss)»**: riparte dal punto in cui si era fermata, tenendo il testo già fatto.
- **«Nuova trascrizione»**: rifà tutto da zero (la prima volta il pulsante si chiama «Trascrivi»); il testo
  precedente resta in `trascrizione-precedente.txt`.
- Nella nota lo stato mostra «trascrizione parziale (10:00 di 59:12)».
- La **versione dell'app** compare in alto accanto al nome MeNoter.

**Novità della 0.9 (Windows) – trascrizione più veloce**
- Thread di whisper sui **core fisici** del processore e non sui processori logici: con l'hyper-threading
  prima ne usava quasi il doppio, e i thread in più rallentavano invece di aiutare.
- **Niente ritentativi** sui pezzi difficili (come su Android): sull'audio delle chiamate potevano
  moltiplicare i tempi.
- Nuovi modelli **compressi (q5)**: "Small veloce" (consigliato, 182 MB) e "Large v3 Turbo veloce"
  (il più preciso, 547 MB). Stesso testo dei modelli pieni, ma molto più rapidi sul processore.
- **Tempi nel registro** (`trascrizione-log.txt` nella cartella della nota): minuti di voce per traccia,
  tempo impiegato da ciascuna e velocità complessiva rispetto alla durata della chiamata.

**Novità della 0.8 (Windows)**
- **Commento sugli screenshot.** Dopo ogni cattura o incolla si apre una finestrella con l'anteprima. Lì scrivi
  cosa contiene l'immagine e cosa deve ricavarne Claude (es. «partecipanti»), anche con scelte rapide: Partecipanti,
  Slide, Agenda, Dati e numeri, Decisioni, Da fare. Il commento va a Claude insieme all'immagine: con «partecipanti»
  il riassunto riporta l'elenco dei partecipanti letto dallo screenshot. Il commento si modifica nella scheda
  Appunti. Se scrivi il testo nella casella degli appunti prima di «Cattura schermo», diventa il commento. La
  finestrella si può disattivare nelle Impostazioni.
- **Call nel browser (Meet, Teams web…).** Chrome ed Edge mostrano i pulsanti della pagina solo quando un programma
  di accessibilità glieli chiede: MeNoter ora lo fa. Se passi a un'altra scheda, la pagina della call non si può
  leggere: vale l'ultimo stato visto finché la scheda della call resta aperta.
- **Impostazioni › «Verifica adesso»:** con una call aperta dice se MeNoter vede il pulsante del microfono e cosa
  legge (il resoconto va anche negli Appunti, per segnalare un'app che non funziona).

**Novità della 0.7 (Windows)**
- **La tua voce solo quando hai il microfono acceso nella call.** MeNoter registra il microfono del PC direttamente:
  prima, anche da silenziato in Teams, quello che dicevi finiva nella trascrizione. Ora legge il pulsante del
  microfono della call (Teams, Meet nel browser, Zoom, Webex) con l'automazione dell'interfaccia di Windows,
  quella dei lettori di schermo: «Riattiva microfono»/«Unmute» = silenziato.
  Legge anche il pulsante del microfono della call nella barra delle applicazioni di Windows 11 (accanto
  all'orologio), che funziona anche con la finestra della call ridotta a icona. Quando sei silenziato, nella tua traccia
  va silenzio (quella degli altri continua). La barra di registrazione dice cosa sta succedendo
  («Sei silenziato in Teams…»). Non c'è un modo ufficiale: Microsoft ha ritirato a giugno 2026 l'API locale di Teams
  che dava questo stato.
- **«Escludi la mia voce»** (pulsante o **Ctrl+Alt+M** da qualsiasi app) per le app di cui non si legge il pulsante
  o quando vuoi parlare senza essere registrato. Non cambia niente nella call.
- Nella nota: per quanto tempo la tua voce è stata esclusa. Impostazioni › Trascrizione: opzione per seguire o no il
  microfono della call.

**Novità della 0.6 (Windows)**
- **Appunti e screenshot al volo durante la registrazione**: nella scheda blu compare una barra per scrivere un
  appunto (Invio), catturare una parte dello schermo o incollare un'immagine/testo copiato. Da **qualsiasi app**
  (anche con Teams in primo piano): **Ctrl+Alt+N** appunto in una finestrella, **Ctrl+Alt+S** cattura una parte
  dello schermo, **Ctrl+Alt+V** incolla quello che hai copiato; una conferma appare in basso a destra.
  Ogni appunto prende il minuto della registrazione.
- **Spunta «Usa nelle elaborazioni AI»** per ogni appunto, reversibile quando vuoi: quelli con la spunta vanno a
  Claude con la trascrizione, al loro minuto (📝 appunti, 🖼 screenshot incollati in Claude come immagini nello
  stesso ordine), e il comando spiega a Claude che fanno parte della riunione. Quelli senza spunta restano solo nella nota.
- Scheda **Appunti** nella nota: elenco con minuto, spunta, modifica del testo, anteprima delle immagini (clic per
  aprirle), eliminazione, e aggiunta di appunti anche dopo la registrazione. Gli appunti sono in `appunti.json` e
  gli screenshot nella cartella `allegati` della nota (sincronizzati con OneDrive/Drive/Box come il resto).

**Novità della 0.5 (Windows)**
- **Più spazio per le risposte**: la nota aperta scorre, e le schede di trascrizione e risposte hanno sempre almeno
  460 pixel anche con la finestra piccola. I comandi per Claude si nascondono con «Nascondi comandi».
- **Trascrizione sempre visibile**: un riquadro sopra «Importa audio» mostra la trascrizione in corso (nota, percentuale,
  tempo che manca) qualunque nota sia aperta; un clic riapre quella nota, dove la barra è aggiornata.
- **Incolla risposta più chiaro**: ogni richiesta mandata a Claude resta tra le «In attesa della risposta di Claude»
  (con l'ora). «Incolla risposta…» mostra cosa c'è negli Appunti (testo o immagine) e chiede a quale richiesta
  appartiene, con quelle in attesa in cima; si può anche cliccare direttamente la richiesta in attesa.

**Novità della 0.4 (Windows)**
- **Icona di MeNoter** (la stessa dell'app Android) sul programma, sulla finestra, nella barra delle applicazioni e
  nell'intestazione; in Impostazioni un pulsante la mette sul Desktop e nel menu Start.
- **Zoom** nelle risposte di Claude, nella trascrizione e nelle immagini: pulsanti − / + oppure Ctrl + rotellina;
  clic sulla percentuale per tornare normale.
- **Sincronizzazione facoltativa con Google Drive, OneDrive e Box** (Impostazioni → Sincronizzazione): ogni nota,
  con l'audio originale, le tracce, la trascrizione, le risposte e le immagini di Claude, viene copiata nella cartella
  MeNoter del servizio, e l'app del servizio (Google Drive per desktop, OneDrive, Box Drive) la carica nel cloud.
  Niente API né password in MeNoter; nel cloud non si cancella mai nulla. In alto a destra lo stato e "sincronizza adesso".
- **Interfaccia nuova** ispirata all'app Android: scheda colorata per la registrazione, comandi per Claude a riquadri
  con icona, note e schede arrotondate.

**Novità della 0.3 (Windows)**
- **Richiesta a Claude in due parti**: la trascrizione arriva come allegato (Claude trasforma da solo un testo lungo
  in un file di testo) e il comando resta scritto nel messaggio. Tu premi Invio. Il .txt completo resta comunque
  nella cartella della nota (pulsante "Mostra il file").
- **Incolla anche le immagini** di Claude (mappe, infografiche): in Claude tasto destro sull'immagine → Copia immagine,
  poi «Incolla risposta». Funziona anche con un file immagine copiato da Esplora file.
- **Risposte e trascrizione modificabili**: si correggono direttamente e si salvano da sole.
- **Trascrizione più sicura**: il salto dei silenzi è molto più prudente (le voci a volume basso non vengono più
  scartate) e si può spegnere nelle Impostazioni; prima di rifare una trascrizione la versione precedente resta in
  `trascrizione-precedente.txt`; in `trascrizione-log.txt` ci sono i numeri di ogni trascrizione (voce trovata, frasi scartate).

**Novità della 0.2 (Windows)**
- **Claude riceve davvero la richiesta**: negli Appunti va il testo (comando + trascrizione), non più il file,
  e con l'app Claude per desktop MeNoter lo **incolla da solo** nella chat nuova: controlli e premi Invio.
  Con il browser, o se l'incolla automatico non riesce, basta Ctrl+V. (Impostazioni: "Incolla da sola la richiesta".)
- Nuovo pulsante **Infografica**, come su Android.
- **Trascrizione più veloce**: whisper lavora solo sui tratti in cui qualcuno parla (in una riunione ogni traccia
  è in silenzio gran parte del tempo) e usa tutti i core del processore tranne uno.


App per PC (Windows 10/11) che registra le chiamate di Teams, Webex, Meet, Zoom… come promemoria personale.
Non entra nella riunione e non usa la registrazione della piattaforma: registra sul PC il tuo microfono e
l'audio che senti, quindi funziona con qualsiasi app di chiamata.

**Scarica**: https://github.com/wind1980/appunti-ai/releases/download/windows/MeNoter-Windows.zip → estrai la
cartella dove vuoi (es. Documenti) e avvia `MeNoter.exe`. La prima volta Windows può mostrare "PC protetto da
Windows": *Ulteriori informazioni → Esegui comunque* (l'app non è firmata).

- **Scegli microfono e uscita audio**: due menu, uno per il microfono (la tua voce) e uno per l'uscita da
  registrare (casse, cuffie, auricolari Bluetooth). Con gli auricolari BT in chiamata scegli la loro voce
  "Auricolare"/"Hands-Free" in entrambi i menu. **Prova audio** fa muovere gli indicatori senza registrare.
- **Registra / Pausa / Fine**. Due tracce separate (io.wav e altri.wav) più audio.wav con tutte e due;
  il PC non va in sospensione durante la registrazione; se si spegne a metà, l'audio fino a quel momento resta.
- **Trascrizione sul PC** con whisper (modello Base, Small o Medium, scaricato una volta sola), con "Io" e
  "Altri" già separati. Nessun audio esce dal computer.
- **Claude con il tuo account Pro**: Riassunto, Azioni, Interlocutori, Mappa, Infografica, Email, Traduci e domanda
  libera (stessi comandi dell'app Android). MeNoter apre Claude e incolla richiesta e trascrizione: tu premi Invio. Copiata la risposta, **Incolla risposta di Claude** la salva nella nota.
- **Importa audio** (mp3, m4a, wav, mp4…) per trascrivere registrazioni fatte altrove.
- Le note sono cartelle normali in **OneDrive\MeNoter** (o Documenti\MeNoter, si cambia nelle Impostazioni):
  audio, trascrizione e risposte si aprono anche senza MeNoter e arrivano sugli altri dispositivi.

È pensata come blocco note personale delle chiamate a cui partecipi. Registrare una conversazione a cui
partecipi è in genere lecito in Italia, diffonderla no; al lavoro valgono anche le regole aziendali, e con
partecipanti in altri Paesi possono servire il consenso o un avviso.

## Novità della 0.13 (Android) – velocità della trascrizione
- **Core consigliati**: il numero di core predefinito non è più fisso a 4 ma calcolato sui core veloci
  del processore (Impostazioni → Trascrizione mostra il valore consigliato e un pulsante per usarlo).
- **Tempo misurato**: in ogni nota compare quanto ci ha messo la trascrizione e quante volte è più veloce
  (o più lenta) del parlato; accanto a ogni modello, la velocità misurata sul telefono e i core usati.
  Così si sceglie il modello con dati veri invece che a occhio.

## Novità della 0.12 (Android) – registrazione a schermo spento

- **Telefono sveglio durante la registrazione** (wake lock): a schermo spento il processore non addormenta MeNoter.
- **Batteria senza restrizioni**: se il risparmio energetico di Android limita MeNoter (succede soprattutto su
  Xiaomi/POCO con HyperOS) la schermata di registrazione lo segnala con il pulsante «Togli le restrizioni»; in
  Impostazioni › Registrazione a schermo spento lo stato e i passi in più per Xiaomi (Nessuna restrizione,
  Avvio automatico, lucchetto nelle app recenti).
- **Diagnostica registrazione** (menu ⋮ della nota): per ogni registrazione un diario con schermo spento/acceso,
  sospensioni dell'app da parte del telefono, tratti in cui il microfono non ha dato audio (riempiti con silenzio),
  riaperture del microfono, inizio/fine chiamata e un riassunto: «registrazione continua» oppure dove si è fermata.
  Si può condividere. Il file è accanto all'audio (`rec-….log`).

## Novità della 0.11 (Android) – registrare le chiamate

- **Registrazione durante le chiamate** di Teams, WhatsApp, Meet, Webex, Zoom e telefono. Android, durante una chiamata,
  lascia usare il microfono solo all'app della chiamata e ai **servizi di accessibilità**: MeNoter ne ha uno
  («MeNoter – registrazione delle chiamate», da attivare una volta in Impostazioni › Accessibilità; non legge e non
  tocca nulla sullo schermo). Se l'interruttore è grigio: Impostazioni › App › MeNoter › ⋮ › «Consenti impostazioni con limitazioni».
- **La registrazione non si perde cambiando uscita** (vivavoce, auricolare, cuffie, Bluetooth, auto): se Android chiude
  il microfono MeNoter lo riapre da sola e riempie il buco di silenzio, così i minuti restano giusti. A inizio e fine
  chiamata il microfono si riapre con la sorgente adatta.
- **Cosa si registra**: la tua voce sempre; **la voce degli altri solo quando esce dal vivavoce**. Con auricolare,
  cuffie, auricolari Bluetooth o auto la voce degli altri non arriva al microfono e Android non la lascia prendere in
  digitale a nessuna app (solo alle app di sistema). MeNoter lo controlla ogni secondo e:
  - mostra nella schermata di registrazione cosa sta registrando, con il pulsante **Metti il vivavoce**;
  - manda un **avviso** con il pulsante Vivavoce quando gli altri non si sentono, e uno se Android le dà solo silenzio;
  - oppure, con **Vivavoce automatico** (Impostazioni › Registrare le chiamate), passa da solo al vivavoce e a fine
    chiamata torna come prima.
- **Proposta di registrare**: quando inizia una chiamata arriva una notifica «Chiamata in corso su Teams/WhatsApp/…»
  con il pulsante Registra; la nota si chiama «Chiamata Teams …».

## Novità della 0.10 (funzioni prese da HiNoter)

- **Interlocutori**: nuovo pulsante. Claude riscrive la trascrizione dividendola per chi parla (nomi veri se si capiscono, altrimenti "Persona 1, 2…"). Nella scheda Trascrizione si passa da "Con interlocutori" a "Originale"; il minuto di ogni intervento porta all'audio. Chi parla lo ricostruisce Claude dal contenuto, non dalla voce.
- **Modelli**: nuovo pulsante con Riassunto breve / normale / dettagliato e i **modelli personali** (Impostazioni › Modelli personali: nome + comando per Claude; tre esempi pronti: Verbale, Appunti di lezione, Punti chiave). Il livello del pulsante "Riassunto" si sceglie nelle Impostazioni.
- **Attività**: salvando la risposta "Azioni", le cose da fare diventano un elenco da spuntare in cima alla scheda "Altro", con responsabile e scadenza modificabili e il pulsante 📅 che apre il Calendario con il promemoria già compilato. Schermata **Attività** (icona in alto nella home) con le attività di tutte le note; in home un riquadro dice quante sono da fare e quante scadute.
- **Domande su più note**: icona 💬 in alto nella home → tocca le note da includere (o "Tutte"), scrivi la domanda; Claude riceve un unico file con riassunti e trascrizioni. La risposta va in una nuova nota "Domanda su N note".
- **Traduci in altre lingue**: il pulsante chiede la lingua (resta l'ultima scelta).
- **Esporta in PDF o Word**: menu ⋮ della nota → "Esporta in PDF o Word…" (anche TXT e Markdown), scegliendo cosa includere. Resta anche "Salva nota completa (OneDrive…)".
- **Ricerca nella trascrizione** con le parole evidenziate; aprendo una nota dalla ricerca della home, la trascrizione è già filtrata sulla parola cercata.

Database versione 6 (nuova tabella delle attività): le note esistenti restano.

Funzioni di HiNoter che restano fuori perché richiedono un server: partecipazione automatica alle riunioni del calendario, link YouTube, trascrizione in tempo reale nel cloud, Wear OS.

## Novità della 0.9

- Sezioni Riassunto / Mappa / Infografica con testo e immagine, nota completa su OneDrive, "Salva in MeNoter" in due passi (sezione e nota). (0.9.1)

## Novità della 0.8

- **Mappa e Infografica come schede doppie**: testo e immagine di Claude stanno nella stessa scheda della sezione Grafica, nell'ordine in cui arrivano (entro 6 ore si abbinano da soli).
- **Incolla anche le immagini**: un'immagine copiata in Claude (tieni premuto → Copia) si incolla in MeNoter come il testo.
- In ogni scheda: "Incolla immagine" / "Incolla il testo di Claude" se manca uno dei due, "Disegna la mappa dall'elenco", condivisione di immagine e testo insieme.

## Novità della 0.7

- **Mappa e Infografica come immagini PNG**: Claude crea un file immagine con l'esecuzione del codice (serve "Esecuzione del codice e creazione di file" attiva nelle impostazioni di Claude).
- **Nuova scheda "Grafica"** in ogni nota: mappe, infografiche, immagini e PDF.
- **PDF**: "Salva in MeNoter" e "Aggiungi immagine o PDF" accettano PDF, con anteprima e visualizzatore pagina per pagina.
- Immagini salvate in Immagini › MeNoter, PDF in Download › MeNoter.

## Novità della 0.6

- **Incolla come…**: nella scheda Riepilogo AI scegli il tipo (Riassunto, Azioni, Mappa concettuale, Infografica, Traduzione, Email, Altro testo).
- **Cambia tipo** di una risposta già salvata dal menu ⋮ (mostra come mappa, infografica o testo).
- **Mappe in formato mermaid** riconosciute e disegnate.
- **Infografica come artefatto** in Claude (si vede già disegnata); MeNoter riconosce anche i frammenti HTML.

## Novità della 0.5

- **Il comando è dentro il file .txt** (in cima, prima della trascrizione), perché l'app Claude scarta il testo del messaggio quando c'è un allegato. Il nome del file indica il comando, es. "Riassunto - Riunione.txt". (0.5.1)
- **Ogni pulsante manda una richiesta completa** (comando + trascrizione): Claude, riaperto da fuori, non torna sulla chat precedente, quindi ogni invio deve bastare da solo. (0.5.2: tolta la modalità "Chat già aperta".)
- **Risposte ripulite**: MeNoter toglie le frasi di apertura e chiusura di Claude; i prompt chiedono di rispondere solo con il contenuto.
- **Mappa concettuale disegnata**: Claude risponde con un elenco a livelli e MeNoter lo disegna come schema ad albero colorato.
- **Infografica**: nuovo pulsante; Claude crea una pagina HTML che MeNoter mostra a schermo intero.
- **Salva come immagine** mappe e infografiche (condividi o salva in Immagini › MeNoter).
- **Immagini**: "Salva in MeNoter" accetta anche immagini e screenshot.

## Novità della 0.4

- **Nuovo nome: MeNoter.** (Il codice interno resta `it.edoardo.appunti`, così gli aggiornamenti si installano sopra senza perdere le note.)
- **Ritorno da Claude in un tocco**: se copi una risposta in Claude e torni nella nota, MeNoter la propone da sola ("Salva come Riassunto").
- **"Salva in MeNoter"** dal menu Condividi propone per prima la nota da cui hai scritto a Claude.
- **Risposte etichettate** (Riassunto, Azioni, Mappa, Email…). Il primo riassunto dà alla nota un titolo vero al posto di "Registrazione …".
- **Domande nella chat già aperta**: dopo un invio, le domande successive copiano solo il testo della domanda e riaprono Claude, senza ricominciare una chat con tutta la trascrizione. Si può sempre scegliere "Nuova chat".

## Novità della 0.3

- **Nuova grafica** ispirata a HiNoter: blu `#4255FF` con sfumatura viola, schede arrotondate, tema chiaro e scuro.
- **Home** con il riquadro "Nuova nota" (registra, importa audio, istruzioni per i vocali di WhatsApp).
- **Registrazione a schermo intero** con timer grande, barre del volume e pulsanti tondi Pausa/Riprendi e Termina.
- **Nota con due schede**: "Riepilogo AI" (le risposte di Claude formattate, con titoli ed elenchi) e "Trascrizione".
- **Barra Claude fissa** in basso: Riassunto, Azioni, Mappa, Traduci, Email con un tocco, più il campo "Chiedi a Claude…" per una domanda libera.

## Novità della 0.2

- **Pausa e ripresa**: la registrazione si mette in pausa e si riprende quante volte vuoi (dall'app o dalla notifica). Va in trascrizione solo quando tocchi "Termina e trascrivi".
- **Salta silenzi e pause** con il rilevatore di voce Silero (1 MB, si scarica da solo): trascrizione molto più veloce.
- **Niente ritentativi** sui pezzi disturbati (si possono riattivare nelle Impostazioni).
- **Veloce subito, preciso dopo**: un modello "principale" veloce trascrive subito; dal menu della nota "Migliora" rifà la trascrizione con il modello preciso, anche solo quando il telefono è in carica. Il testo vecchio resta finché il nuovo non è pronto.
- **Recupero**: se l'app viene chiusa durante una registrazione, all'apertura successiva la registrazione diventa una nota.

## Cosa fa

- **Registra** dal microfono, anche a schermo spento, con pausa e ripresa.
- **Importa** audio e video: dal pulsante in alto o dal menu Condividi di altre app (WhatsApp, registratore, galleria) → "Trascrivi con Appunti".
- **Trascrive offline** a blocchi di 5 minuti, in background. Il testo compare man mano. Se Android interrompe il lavoro, riparte dall'ultimo blocco.
- **Manda a Claude** con quattro pulsanti: Riassumi, Traduci, Mappa mentale, Chiedi. Le trascrizioni lunghe partono come file `.txt` allegato.
- **Salva le risposte di Claude** nella nota: copiale in Claude e tocca "Incolla", oppure seleziona il testo → Condividi → "Salva in Appunti".
- Ricerca in titoli, trascrizioni e risposte. Riascolto con salto al paragrafo (tocca il minuto).
- Impostazioni: download o importazione del modello Whisper, lingua, core usati, nomi ricorrenti, prompt modificabili.

## Come compilarla

1. Installa [Android Studio](https://developer.android.com/studio) (versione Ladybug o più recente).
2. Estrai lo zip e in Android Studio scegli **File → Open** sulla cartella `AppuntiAI`.
3. Al primo avvio Android Studio scarica Gradle e le librerie. Se chiede di installare **SDK 35**, **NDK 27.2.12479018** o **CMake 3.22.1**, accetta. Altrimenti: *Tools → SDK Manager → SDK Tools* → spunta "NDK (Side by side)" e "CMake".
4. Sul telefono attiva *Opzioni sviluppatore → Debug USB*, collegalo al PC e premi **Run ▶**.
   In alternativa: *Build → Build App Bundle(s) / APK(s) → Build APK(s)*, poi copia `app/build/outputs/apk/debug/app-debug.apk` sul telefono e installalo.

La prima compilazione dura qualche minuto, perché compila anche whisper.cpp in C++.

## Primo uso

1. Apri l'app → **Impostazioni** → scarica il modello **Small** (181 MB) e tocca "Usa questo".
2. Registra un minuto di prova e guarda quanto impiega la trascrizione.
3. Se è veloce, prova **Large v3 Turbo – italiano** (qualità migliore, più lento). Se è lento, usa **Base**.
4. In Claude crea un Progetto "Appunti" con le tue istruzioni fisse: i prompt dei pulsanti si sommano a quelle.

## Da verificare sul tuo telefono

- Che l'app Claude riceva sia il testo nel messaggio sia il file `.txt` allegato. Se il file non arriva, attiva o disattiva "Manda sempre la trascrizione come file" nelle Impostazioni.
- La velocità della trascrizione con i diversi modelli e numeri di core.

## Limiti noti

- Non distingue chi parla.
- Non registra l'audio delle chiamate di Meet, Teams o Zoom (Android lo impedisce): registra dal microfono con il vivavoce e avvisa i partecipanti.
- La libreria è compilata per ARMv8.2 (telefoni dal 2018 circa). Su telefoni più vecchi l'app si chiude all'avvio della trascrizione: in `app/src/main/cpp/CMakeLists.txt` sostituisci `armv8.2-a+fp16+dotprod` con `armv8-a`.
- Il codice Kotlin è stato scritto senza poterlo compilare (l'ambiente di sviluppo non aveva accesso agli strumenti Android). La parte nativa invece è stata compilata e provata. Se Android Studio segnala errori alla prima compilazione, copiali e li sistemiamo.

## Struttura

```
app/src/main/
  cpp/                      whisper.cpp 1.8.5 (MIT) + ponte JNI
  java/it/edoardo/appunti/
    audio/                  registrazione, decodifica audio → 16 kHz
    whisper/                modelli e chiamate a whisper.cpp
    work/                   trascrizione in background (WorkManager)
    share/                  condivisione verso Claude
    data/                   database (Room), impostazioni, prompt
    ui/                     schermate (Jetpack Compose)
```

whisper.cpp è di Georgi Gerganov e collaboratori, licenza MIT (vedi `app/src/main/cpp/whisper.cpp/LICENSE`).
