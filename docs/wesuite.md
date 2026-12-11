# WeSuite and WeMaps

Nota 1.2.0 connects to WeMaps 0.2.0 using WeSuite storage protocol 1.
Both applications remain usable independently, with no server account or token.

## Workspace and profile

The default workspace is `%LOCALAPPDATA%/WeSuite`. Personal note records, profile
and encrypted attachments are shared; maps, chat containers and app preferences
remain independently owned:

| Folder | Owner and contents |
| --- | --- |
| `profile` | Shared local identity, display name and picture |
| `notes/*.wedata` | Shared personal note records |
| `notes/conversations` | Nota's chat archive, preferences, drafts and local network state |
| `maps` | WeMaps documents |
| `shared` | Encrypted content-addressed image attachments |
| `apps` | Compatible app registrations, preferences and local open-note requests |

Only personal chats are exported. The profile's name and image are shared while
existing network IDs, device identity and trust keys stay intact. Shared profile
changes are also queued for Nota's existing network contacts. The local profile
is scoped to this Windows user and workspace; it is not an online login.

Records are compressed and encrypted with Windows DPAPI for the current Windows
user. A custom file extension alone does not provide encryption. Back up the
whole workspace while both apps are closed. Copying it to a different Windows
account is not a supported portable export.

## Migration and independent installation

On the first compatible normal startup, a closed legacy Nota archive is copied
and verified into `notes/conversations`; the new path is saved and the original
is retained. Existing destinations are never merged or overwritten. A legacy
instance still holding the archive prevents migration until it closes.

Portable `Dati` folders stay beside the executable. Paths explicitly saved by
1.2.0 are respected on later launches. The setup defaults to WeSuite; upgrading
an installation that used the old default imports a verified copy. Uninstalling
Nota removes only its owned files and configured archive when requested. Shared
profile, note records and map attachments remain for other WeSuite apps.

The workspace can be selected by WeMaps setup, through the existing
`HKCU/Software/WeSuite` Workspace value, or with `--wesuite <root>` in Nota.
`--data <archive>` bypasses archive migration. Tests pass both options so their
synthetic archives never join the user's shared workspace.

## Linked notes

A personal note's menu offers **Add to WeMaps**. WeMaps can add nodes to Nota and
request opening the corresponding note. Compatible apps are located through
workspace registration, not hardcoded installation folders. Missing apps do not
block editing: saved changes are picked up when the other app opens later.

Text, images, quotes and completion dates use revision-checked shared records.
A conflicting local edit is preserved as an additional saved note. Linked map
references protect notes from automatic retention. Removing a chat placement
preserves a note still referenced by a map; it can be added back later. Undoing
an unlinked deletion restores its shared record and stable ID.

Refresh checks file metadata before decoding changed records. It preserves the
active composer and caret, and waits while editing, sharing, selecting messages
or using settings. If shared storage is busy or unavailable, local saves still
complete and synchronization retries. Retention pauses while reference state
cannot be read. Network conversations never enter the map workspace.

`shared/Workspace.cs` is vendored verbatim from WeMaps. Do not change protocol 1
in one application without checking compatibility with the other.

## Verification

```powershell
./outputs/Nota/Compila.ps1 -OutputPath ./work/Nota-next.exe -ReleaseName 1.2.0
./tests/Verifica-WeSuite.ps1
./tests/Verifica-UI.ps1
./tests/Verifica-Aggiornamenti.ps1 -CandidatePath ./work/Nota-next.exe
./tests/Verifica-RiavvioAggiornamento.ps1 -CandidatePath ./work/Nota-next.exe
```

Tests use disposable data and offscreen or isolated desktop windows. They do not
stop or replace the active installation. See [update compatibility](aggiornamenti.md)
for the one-time manual upgrade from 1.0.0/1.1.0 after the repository transfer.
