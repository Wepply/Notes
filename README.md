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
ignorata da Git. Non aprono Teams o Codex e non inviano messaggi reali.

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
- Layout ispirato a Messaggi: bubble raggruppate con coda sull'ultima del gruppo,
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
- Condivisione verso Codex, bozza nella chat Teams aperta e pannello Windows.

Appunti, allegati, impostazioni personali, backup e file di lavoro restano fuori
dal repository. I loghi inclusi appartengono ai rispettivi titolari.
