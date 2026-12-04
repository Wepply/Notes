# Aggiornamenti dalle release

Nota controlla `https://api.github.com/repos/sean-pegoraro-sorgetech/Notes/releases/latest`
a ogni avvio, senza credenziali. Commit e tag senza release non attivano aggiornamenti.
Le release devono essere pubbliche, definitive (non draft/prerelease), contrassegnate
come **Latest**, con un tag che appartiene alla cronologia di **main**. Il controllo
confronta il commit del tag con main anche sul client.

## Pubblicare una versione

1. Integrare e inviare le modifiche in main.
2. In GitHub → Releases → Draft a new release, creare un tag su main, per esempio
   `v4.1.0`. Usare come **titolo della release** `4.1.0`, `v4.1.0` oppure `Nota 4.1.0`.
   I numeri devono crescere: la versione deriva dal titolo, non dal tag né dai commit.
3. Pubblicare la release definitiva come Latest. Il workflow **Pacchetti Nota**
   compila il tag, esegue i controlli e allega `Nota-Setup.exe`, `Nota-portatile.zip`,
   `Nota-update.zip` e `SHA256SUMS.txt`.
4. Attendere che il workflow termini. Se un'app controlla nel frattempo, mostrerà
   il pulsante per riprovare; nessun file incompleto viene installato.

Non rinominare una release già distribuita: eseguibile e titolo devono coincidere.
In caso di errore si può rieseguire il workflow dalla pagina Actions. Per annullare
una versione distribuita, pubblicare la correzione con un numero superiore:
l'app non effettua downgrade. Le vecchie copie di Nota senza updater richiedono
un primo aggiornamento manuale; questa build introduce il controllo automatico.

## Sul PC

La versione appare in basso a sinistra nella sidebar; un clic controlla gli
aggiornamenti. Il controllo iniziale è silenzioso, il download mostra una piccola
barra di avanzamento. Nota salva bozza, allegati e punto di lettura, aspetta la
chiusura di eventuali finestre di impostazioni e si riavvia nella modalità corrente
(finestra, compatta, barra o logo). Una copia minimizzata resta in background.

In caso di errore appare **Aggiorna Nota**. Il clic riprova; il tasto destro offre
anche la pagina GitHub per l'installazione manuale (utile per cartelle protette).
Senza rete l'app rimane utilizzabile. Un aggiornamento fallito non viene
ritentato automaticamente in un ciclo: la stessa release richiede un clic.

Il download accetta solo HTTPS GitHub e i suoi host di distribuzione, controlla
dimensione e SHA-256 forniti dall'API GitHub, rifiuta percorsi ZIP inattesi e
verifica che il ProductVersion dell'eseguibile coincida con il titolo. Queste
verifiche si basano sull'accesso HTTPS alla repo; non sono una firma Authenticode.
Nel pacchetto entrano solo eseguibile, configurazione .NET e guida. L'updater non
tocca `Nota.settings.json`, chat, immagini o impostazioni personali.

Il processo separato attende l'uscita di Nota, conserva i file precedenti in
`%LOCALAPPDATA%\Nota\Updates\<id>\backup` e verifica l'avvio della nuova build.
Se l'avvio non riesce, ripristina i file precedenti e riapre Nota. Questo rollback
riguarda i binari: eventuali future migrazioni dell'archivio devono mantenere la
propria compatibilità e i propri backup. Nessun processo esterno viene terminato.

Il token del workflow è il `GITHUB_TOKEN` temporaneo di GitHub Actions e non entra
nei pacchetti. Non esiste un token condiviso incorporato nell'app: renderlo
utilizzabile ma impossibile da estrarre non sarebbe una protezione realizzabile.

## Build e verifiche locali

```powershell
./outputs/Nota/Pacchetto.ps1 -ReleaseName 'Nota 4.1.0'
./tests/Verifica-Aggiornamenti.ps1 -CandidatePath ./outputs/Nota/dist/Nota.exe
./tests/Verifica-RiavvioAggiornamento.ps1 -CandidatePath ./outputs/Nota/dist/Nota.exe
```

Senza `-ReleaseName`, la build conserva la versione iniziale `4.0.2`; non deve
inventare una nuova versione a ogni commit. I test usano metadati e cartelle
sintetiche: non pubblicano release e non modificano l'installazione attiva.
Il secondo controllo avvia realmente l'updater e Nota su un desktop Win32
isolato e mai mostrato, verificando sia l'avvio riuscito sia il rollback.
