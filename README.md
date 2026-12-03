# Nota

App Windows leggera per appunti personali organizzati come chat: testo, immagini,
citazioni, attività completate e condivisione. Interfaccia nativa WPF, dati locali,
nessun account richiesto per l'uso personale.

## Sorgenti e compilazione

Il progetto è in `outputs/Nota/`. Richiede Windows, .NET Framework 4.8 e il Windows
SDK 10.0.19041.0 per l'integrazione con il pannello di condivisione.

```powershell
.\outputs\Nota\Compila.ps1
```

La compilazione rigenera logo e icone, esegue i test del modello e produce
`outputs/Nota/Nota.exe`. Tenere `Nota.exe.config` accanto all'eseguibile.
La guida d'uso è in [LEGGIMI.txt](outputs/Nota/LEGGIMI.txt).

I controlli UI creano dati sintetici e renderizzano le finestre fuori schermo:

```powershell
.\tests\Verifica-UI.ps1
```

Verificano selezione, citazioni, condivisione simulata, layout stretto, modalità
compatta, temi, pulsanti hover, continuità del punto di lettura, transizioni del
composer e modalità desktop trasparente. Immagini e archivi di test finiscono in `work/`,
ignorata da Git. Non aprono Teams, Codex o Claude e non inviano messaggi reali.

## Utilizzo

- Doppio Ctrl destro: mostra/nasconde Nota; Ctrl+Alt+Spazio è l'alternativa.
- Invio: salva una nota. Doppio Invio rapido: sposta la nota a sinistra.
- Maiusc+Invio: nuova riga. Ctrl+V o trascinamento: aggiungi immagini.
- Chat rinominabili, riordinabili con trascinamento e fissabili in cima.
  Citazioni, modifica e azioni multiple sui messaggi.
- Lucchetto: vista compatta e sempre in primo piano.
- Modalità desktop, separata dal lucchetto: pulsante a quattro riquadri accanto
  al lucchetto, chat trasparente nell'angolo inferiore destro sopra la taskbar.
  A riposo resta il composer semitrasparente; hover o doppio Ctrl destro
  riattivano la chat. Il pulsante a sinistra dell'input torna alla finestra normale.
  Menu, citazioni, immagini, selezione e condivisione rimangono disponibili.
- Layout ispirato a Messaggi: bubble raggruppate con angoli raccordati,
  sidebar compatta, input a pillola e stato di focus discreto.
- Ogni chat conserva punto di lettura e cursore nella bozza durante la sessione;
  chiudere una ricerca riporta al punto precedente. Una freccia discreta consente
  di tornare all'ultimo messaggio quando si legge più in alto.
- Spunte e modifiche aggiornano le bubble esistenti senza ricostruire l'elenco.
  Il composer cresce dolcemente e le azioni hover tollerano il passaggio del mouse.
- Transizioni di sidebar, invio, spostamento e completamento dei messaggi,
  riordino delle chat e dialoghi. Animazioni native WPF brevi, con rispetto della
  preferenza Windows e un'opzione Riduci animazioni nelle impostazioni avanzate.
- Nuovi loghi vettoriali: trasparenti come predefiniti per app, icone Windows e
  area di notifica, con variante su sfondo opzionale e due colori personalizzabili.
- Quattro temi con anteprima: **iMessage Blu, Verde, Grafite e Rosa**. Una sezione
  avanzata permette di regolare 30 colori per area, separatamente in chiaro e scuro,
  oltre a carattere e logo. Le personalizzazioni esistenti restano disponibili.
- Integrazioni facoltative: invio immediato a Codex e Claude, bozza nella chat
  Teams aperta e pannello Windows per Outlook/altre app. Nessuna integrazione
  viene abilitata automaticamente.
- Personalizza → Azioni: scegli e riordina i pulsanti della toolbar hover.
  Le azioni nascoste rimangono nel menu a tre puntini.

Appunti, allegati, impostazioni personali, backup e file di lavoro restano fuori
dal repository. I loghi inclusi appartengono ai rispettivi titolari.

## Installazione e pacchetti

```powershell
.\outputs\Nota\Pacchetto.ps1
```

Produce in `outputs/Nota/dist/` **Nota-Setup.exe** e **Nota-portatile.zip**.
Il setup usa lo stesso piccolo eseguibile nativo, con procedura iniziale integrata:
nessun servizio, browser incorporato o runtime aggiuntivo. Default per utente:

- programma: `%LOCALAPPDATA%\Programs\Nota`;
- dati: `%LOCALAPPDATA%\Nota\Dati`;
- collegamento nel menu Start e voce di disinstallazione nelle app di Windows.

Il setup permette di cambiare cartelle. La disinstallazione conserva i dati.
La versione portatile propone anche l'uso con `Dati` accanto all'eseguibile.
Il percorso dei sorgenti usato per lo sviluppo è `Documents/repos/nota`.

## Archivio locale v2

| Percorso | Contenuto |
| --- | --- |
| `archivio.json` | Indice, ordine e fissaggio delle chat |
| `impostazioni.json` | Aspetto, finestra, integrazioni e preferenze |
| `chat/<id>.json` | Messaggi di una singola chat |
| `bozze/<id>.json` | Testo, citazione e immagini della bozza |
| `immagini/` | Allegati originali |

I salvataggi scrivono solo i file cambiati, con journal di recupero per operazioni
interrotte e copia `.bak` del contenuto confermato. La migrazione conserva il vecchio
`note.json` come `note.migrato-v1.json` e una copia di sicurezza. L'archivio attivo
è ancora caricato in memoria: questa versione riduce soprattutto le riscritture
su disco. Per un backup completo copia l'intera cartella dati a Nota chiusa.
I file delle chat eliminate vengono conservati fuori dall'indice per recupero.

## Integrazioni e dispositivi vicini

Impostazioni → Integrazioni rileva installazioni Store ed eseguibili nelle cartelle
usuali. Se necessario si può indicare il percorso dell'exe. Codex e Claude usano
l'accessibilità dell'app desktop e provano l'invio una sola volta dopo aver
verificato la bozza. Dopo l'azione Invio, un editor sostituito dall'app non genera
un falso errore né un reinvio. “Invio richiesto” non è una ricevuta di consegna.
Una bozza già presente non viene sovrascritta. La compatibilità dipende anche
dall'interfaccia esposta dalla versione dell'app esterna.

Il rilevamento dei dispositivi vicini è **spento inizialmente**. Se attivato cerca
altre copie di Nota aperte, con la stessa funzione attiva, nella sottorete IPv4
privata. Usa multicast UDP `239.255.78.79:47832`, TTL 1, con annunci ogni 60 secondi
ed elenco che scade dopo 150 secondi. Scambia soltanto protocollo, ID e nome del
PC: **non trasferisce né sincronizza note**. Non modifica il firewall. Reti che
isolano i client o bloccano multicast possono impedirne il rilevamento.

Verifica aggiuntiva del focus: `tests/Verifica-Focus.ps1` usa un desktop Win32
isolato mai mostrato all'utente. `tests/Verifica-Discovery.ps1` legge i pacchetti
installati e prova il protocollo su loopback, senza messaggi sulla LAN.

Le icone di Claude e Teams sono le risorse pubbliche dei rispettivi pacchetti
Windows installati; il blossom OpenAI è quello ufficiale fornito dall'utente.
Tutti i marchi appartengono ai rispettivi titolari.
