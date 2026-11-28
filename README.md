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
compatta, temi e pulsanti hover. Immagini e archivi di test finiscono in `work/`,
ignorata da Git. Non aprono Teams o Codex e non inviano messaggi reali.

## Utilizzo

- Doppio Ctrl destro: mostra/nasconde Nota; Ctrl+Alt+Spazio è l'alternativa.
- Invio: salva una nota. Doppio Invio rapido: sposta la nota a sinistra.
- Maiusc+Invio: nuova riga. Ctrl+V o trascinamento: aggiungi immagini.
- Più chat rinominabili, citazioni, modifica, fissaggio e azioni multiple.
- Lucchetto: vista compatta e sempre in primo piano.
- Layout ispirato a Messaggi: bubble aderenti al testo, anteprime delle chat,
  input a pillola e preset blu/grigio **Messaggi**. I colori personalizzati restano.
- Condivisione verso Codex, bozza nella chat Teams aperta e pannello Windows.

Appunti, allegati, impostazioni personali, backup e file di lavoro restano fuori
dal repository. I loghi inclusi appartengono ai rispettivi titolari.
