# Nota

App Windows leggera per appunti personali organizzati come chat: testo, immagini,
citazioni, attività completate e condivisione. Interfaccia nativa WPF, dati locali,
nessun account richiesto per l'uso personale.

**Aggiornamenti automatici:** a ogni avvio Nota controlla l'ultima release pubblica
su GitHub, scarica e verifica il pacchetto, salva la bozza e si riavvia. Versione,
avanzamento e pulsante per riprovare sono in fondo alla sidebar. I semplici commit
non attivano aggiornamenti. Il nome della release determina la versione del
binario; il tag deve appartenere a main. [Guida alle release](docs/aggiornamenti.md).

La versione 4.0.2 aggiunge anteprime facoltative sopra il logo della barra chiusa:
il clic apre la chat di origine e mette il focus sulla scrittura. Il marchio è
senza fondino e dispone di contrasto automatico, bianco, nero o due colori propri.
Il contrasto campiona otto pixel circostanti una volta al secondo, in background,
solo mentre il logo automatico è visibile; non salva immagini.
`tests/Verifica-LogoBarra.ps1` controlla il cambio di contrasto e l'apertura della
chat con sfondi sintetici su un desktop isolato.

La versione 4.0.1 corregge l'allineamento del cerchio nella barra, rimuove il
fondino dei nuovi messaggi e rende stabile il riordino delle azioni anche durante
i salvataggi in background. Gli hover temporanei vengono ripristinati al clic
e alla chiusura dei menu, mantenendo le selezioni effettive.
`tests/Verifica-Interazioni.ps1` controlla queste interazioni con eventi sintetici
su un desktop Win32 isolato, mai mostrato all'utente.

## Sorgenti e compilazione

Il progetto è in `outputs/Nota/`. Richiede Windows, .NET Framework 4.8 e il Windows
SDK 10 per l'integrazione con il pannello di condivisione.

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
- Puntina: vista compatta e sempre in primo piano.
- Modalità desktop, separata dalla vista compatta: pulsante con la mini finestra
  accanto alla puntina, chat trasparente sopra la taskbar.
  A riposo resta il composer semitrasparente; hover o doppio Ctrl destro
  riattivano la chat. Il pulsante a sinistra dell'input torna alla finestra normale.
  Menu, citazioni, immagini, selezione e condivisione rimangono disponibili.
- Layout ispirato a Messaggi: bubble raggruppate con angoli raccordati,
  sidebar compatta, input a pillola e stato di focus discreto.
- Ogni chat conserva il punto di lettura anche al riavvio e il cursore nella bozza durante la sessione;
  chiudere una ricerca riporta al punto precedente. Una freccia discreta consente
  di tornare all'ultimo messaggio quando si legge più in alto.
- Spunte e modifiche aggiornano le bubble esistenti senza ricostruire l'elenco.
  Il composer cresce dolcemente e le azioni hover tollerano il passaggio del mouse.
- Transizioni di sidebar, invio, spostamento e completamento dei messaggi,
  riordino delle chat e dialoghi. Animazioni native WPF brevi, con rispetto della
  preferenza Windows e un'opzione Riduci animazioni nelle impostazioni avanzate.
- Nuovi loghi vettoriali: trasparenti come predefiniti per app, icone Windows e
  area di notifica, con variante su sfondo opzionale e due colori personalizzabili.
- Nove temi con anteprima: iMessage Blu, Verde, Grafite, Rosa, Ambra, Abisso,
  Argilla, Gesso e Prisma. Una sezione
  avanzata permette di regolare 30 colori per area, separatamente in chiaro e scuro,
  oltre a carattere e logo. Le personalizzazioni esistenti restano disponibili.
- Condivisione: invio immediato a Codex e Claude, bozza nella chat Teams aperta
  e pannello Windows per Outlook/altre app. Codex e Claude richiedono un
  collegamento esplicito; Teams è disponibile direttamente.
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
| `chat/<id>.nota` | Messaggi compressi e cifrati di una singola chat |
| `bozze/<id>.nota` | Bozza compressa e cifrata |
| `immagini/*.nimg` | Allegati cifrati, senza ricompressione distruttiva |
| `profilo.json` | Nome, immagine e ID del profilo locale |
| `rete.json` | Persone conosciute, gruppi e coda di invio |
| `identita.bin` | Certificato privato protetto da Windows DPAPI |

I salvataggi scrivono solo i file cambiati, con journal di recupero per operazioni
interrotte e copia `.bak` del contenuto confermato. La migrazione conserva il vecchio
`note.json` come copie di sicurezza cifrate `.nota-backup`. L'archivio attivo
è ancora caricato in memoria: questa versione riduce soprattutto le riscritture
su disco. Per un backup completo copia l'intera cartella dati a Nota chiusa.
La pulizia di conservazione rimuove anche file orfani e allegati non più usati, preservando immagini ancora presenti in citazioni e bozze.

## Integrazioni e dispositivi vicini

Impostazioni → Integrazioni rileva installazioni Store ed eseguibili nelle cartelle
usuali. Se necessario si può indicare il percorso dell'exe. Codex e Claude usano
l'accessibilità dell'app desktop e provano l'invio una sola volta dopo aver
verificato la bozza. Dopo l'azione Invio, un editor sostituito dall'app non genera
un falso errore né un reinvio. “Invio richiesto” non è una ricevuta di consegna.
Una bozza già presente non viene sovrascritta. La compatibilità dipende anche
dall'interfaccia esposta dalla versione dell'app esterna.

Le chat in rete sono **spente inizialmente**. Attivale in Impostazioni →
Integrazioni su entrambi i PC; in Profilo scegli nome e immagine. Nota crea una
conversazione per ogni persona rilevata. Il nome dato alla chat resta locale.
Le sezioni Fissate, Chat e Gruppi si comprimono; puoi scegliere se mostrare le
persone sempre oppure soltanto quando online. “Nuova chat” offre appunti personali
o un gruppo di 3–16 partecipanti, con elenco fissato alla creazione.

Il rilevamento usa multicast UDP `239.255.78.79:47832`, TTL 1, con annunci ogni
60 secondi e scadenza dopo 150 secondi. Il trasporto è diretto su TCP `47833`,
TLS 1.2 con certificati reciproci e impronte memorizzate al primo contatto.
Le impronte sono consultabili in Profilo e nel menu della persona: il primo
contatto usa fiducia al primo utilizzo, non una verifica fuori banda automatica.
La chiave privata è protetta da DPAPI per questo utente Windows; non è un account
cloud trasferibile copiando i file su un altro PC. La rete deve permettere
multicast e TCP locale; Nota non modifica automaticamente il firewall.

Ogni destinatario ha una coda su disco. La ricezione è idempotente e viene
confermata dopo il salvataggio, con ritentativi quando la persona torna online.
Testo, citazioni e immagini viaggiano nella stessa connessione cifrata; limite
per messaggio: 100.000 caratteri e 16 MB di immagini. I gruppi inviano una copia
direttamente a ciascun partecipante, senza server o relay. Gli appunti personali
non vengono trasmessi. Modifiche ed eliminazioni di messaggi già condivisi
restano locali in questa versione.

I messaggi propri sono sempre a destra, i ricevuti a sinistra. Solo quelli propri
mostrano lo stato accanto all'orario: orologio grigio (in coda), aereo grigio
(salvato da tutti i destinatari), occhio nel colore accento (visto da tutti).
Le ricevute partono soltanto per contenuti visibili nella finestra attiva.

In Aspetto scegli se aprire le chat sull'ultimo messaggio o sull'ultima posizione
letta, ora salvata anche su disco. L'elenco viene rivelato dopo il posizionamento,
senza mostrare lo scorrimento iniziale. Dati e cartelle offre una disinstallazione
completa con conferma esplicita: programma, archivio, allegati, profilo e chiavi.
La rimozione standard di Windows conserva i dati; la scelta completa rimuove i
file di Nota nel percorso configurato, senza seguire copie di backup esterne.

`tests/Verifica-Rete.ps1` prova tre nodi TLS su loopback: coda offline e riavvio,
immagini, deduplicazione, gruppi, alias locali, ricevute e rifiuto di chiavi diverse.
`tests/Verifica-Disinstallazione.ps1` controlla il piano di rimozione senza eseguirlo.

Verifica aggiuntiva del focus: `tests/Verifica-Focus.ps1` usa un desktop Win32
isolato mai mostrato all'utente. `tests/Verifica-Discovery.ps1` legge i pacchetti
installati e prova il protocollo su loopback, senza messaggi sulla LAN.

Le icone di Claude e Teams sono le risorse pubbliche dei rispettivi pacchetti
Windows installati; il blossom OpenAI è quello ufficiale fornito dall'utente.
Tutti i marchi appartengono ai rispettivi titolari.

## Conservazione e protezione degli archivi

Valori iniziali: messaggi nelle conversazioni tra persone **7 giorni dalla creazione**;
appunti personali **14 giorni dal completamento**, soltanto se fatti. Per gli
appunti già completati prima di questo aggiornamento il conto parte dalla
migrazione, perché la vecchia versione non registrava la data di completamento.
Dati e cartelle offre i preset 1, 3, 7, 14, 30, 60 e 90 giorni; non permette di
cambiare le condizioni di eliminazione o disattivare la regola.

Il menu del messaggio offre **Salva in chat / Non salvare in chat**, una protezione
locale. I fissati sono sempre protetti; nelle conversazioni il fissaggio e la sua
rimozione vengono inviati a tutti i partecipanti, anche con una coda offline.
Un fissaggio arrivato in ritardo può ripristinare il messaggio scaduto, verificando
il contenuto contro l'impronta registrata alla ricezione. Rimuovere una protezione
non azzera il tempo: se la scadenza è passata, la pulizia successiva elimina il
messaggio. La pulizia gira all'avvio e ogni minuto; non cancella una modifica aperta.

I `.nota` usano GZip e Windows DPAPI (utente corrente), non una chiave nascosta
nell'eseguibile. Anche gli allegati `.nimg` sono protetti da DPAPI. Le immagini
vengono decifrate temporaneamente in `%TEMP%/Nota-Cache` per visualizzazione e
condivisione; la cache viene pulita alla chiusura e dopo un avvio che segue un crash.
La disinstallazione completa comprende le cache associate all'archivio.

Copiare questi file su un altro account/PC non consente di leggerli semplicemente
installando Nota. La lettura richiede le chiavi dell'utente Windows originale.
Questa versione non offre ancora un'esportazione trasferibile con password o
chiave di recupero. L'estensione personalizzata non è la protezione: qualsiasi
software autorizzato ad accedere alla chiave dell'utente può decifrare i dati.
Indice, impostazioni, nome/foto del profilo e metadati di consegna restano JSON;
non contengono il testo dei messaggi. Le copie di backup esterne fatte in passato
non vengono cercate né modificate dalla conservazione automatica.

`tests/RetentionCheck.cs` verifica scadenze, eccezioni, riavvio, compressione,
cifratura, manomissione e cache degli allegati. I test di rete comprendono anche
il fissaggio condiviso e il suo recapito dopo una scadenza locale.

## Barra, notifiche e rifiniture (4.0)

- Il pulsante a sinistra del ritorno alla finestra comprime la barra in un cerchio
  con il logo. Clic o doppio Ctrl destro espandono e riportano il focus all’input.
- Badge nell’elenco chat, sul pulsante sidebar, nel cerchio, sui tre puntini e nel
  selettore chat. L’anteprima passiva appare solo per la chat corrente, è
  semitrasparente e non genera ricevute di lettura. Si disattiva in Personalizza → Barra.
- La stessa sezione regola l’altezza fino all’area utile del monitor (minimo 360 DIP).
  Il bordo superiore sfuma; i messaggi entrano con una breve traslazione verso l’alto.
- Divisore Nuovi messaggi e pillola per raggiungere il fondo, senza interrompere chi
  legge più in alto. Il divisore scompare dopo la lettura conservando la posizione.
- Immagini prima della didascalia: griglia fino a quattro celle, +N e galleria di
  miniature per tutti gli allegati. L’incolla supporta PNG, bitmap/DIB e immagini
  incorporate nei frammenti HTML senza scaricare URL da Internet.
- Nome e foto del mittente si aggiornano; gli alias locali restano invariati. I
  messaggi ricevuti non sono modificabili. L’indicatore di scrittura usa eventi
  cifrati transitori, senza contenuto, scadenza 6 secondi e nessuna coda persistente.
- Personalizza → Azioni mostra la vera disposizione della toolbar e il menu verticale:
  drag-and-drop e alternativa Alt + frecce. Le altre azioni rimangono tutte presenti,
  tranne operazioni non pertinenti o integrazioni non collegate.
- Teams prepara di default una bozza completa; Codex e Claude rimangono facoltativi.
  Feedback e Annulla sono sopra il composer; errori di invio offrono Riprova.
- Cinque nuovi preset con varianti chiare/scure e anteprima viva dei colori avanzati.
  Icone vettoriali coerenti, animazioni brevi e rispetto di Riduci animazioni.

`ExperienceCheck` verifica i nuovi stati e renderizza schermate sintetiche.
`NetworkCheck` copre anche profili, alias e scrittura transitoria. Il test di focus
nativo include compressione/espansione del cerchio su un desktop mai mostrato.
Il clipboard del browser viene simulato: il test non legge o cambia quello dell’utente.
