# Nota

A small native Windows app for thoughts, images and tasks, organized as personal
chats. Built with WPF and .NET Framework 4.8, with local storage and no embedded
browser. Personal notes require neither an account nor an internet connection.

[Download the latest release](https://github.com/Wepply/Notes/releases/latest)
· [Release notes](CHANGELOG.md) · [User guide](outputs/Nota/LEGGIMI.txt)

## Everyday use

- Double-tap **right Ctrl** to show or hide Nota. **Ctrl+Alt+Space** is the fallback.
- **Enter** saves a note; a quick second Enter moves it left. **Shift+Enter** adds
  a line. Personal conversations remember drafts and reading positions.
- Paste or drop images, or use **+** to browse folders with thumbnails and multiple
  selection. Images appear before the caption, in a four-cell grid with a gallery.
- Hover over a message to quote, share, edit, complete or open more actions.
  Select several messages to share, delete or change their completion state.
- Drag chats to reorder or pin them. Right-click a chat to rename or delete it.
  Pinned, Chat and Groups sections can collapse independently.
- The pin button opens a compact, always-on-top window. The separate desktop bar
  floats above the taskbar, fades when idle and can collapse to the Nota logo.
- Badges follow unread messages through the sidebar, bar, logo and chat picker.
  Optional incoming previews open the corresponding conversation when clicked.

The interface uses grouped message bubbles, subtle focus states and short native
animations. **Settings → Appearance** offers Italian/English, light/dark/system
mode, nine themes, fonts, reduced motion and chat opening behavior. Changing the
language restarts Nota after saving drafts. **Customize** exposes 30 separate
colors, both logo colors, bar geometry and draggable message actions. Settings
preview immediately; Cancel restores previous preferences.

## Install or use a portable copy

Run **Nota-Setup.exe** to install for the current Windows user, without elevation.
The setup offers language and folder choices. Defaults:

| Item | Location |
| --- | --- |
| App | `%LOCALAPPDATA%\Programs\Nota` |
| Data | `%LOCALAPPDATA%\WeSuite\notes\conversations` |
| Source checkout | `Documents/repos/nota` |

The portable ZIP contains `Nota.exe`, `Nota.exe.config` and `LEGGIMI.txt`. Run the
executable and choose **Use portable version** to keep `Dati` next to it. Keep the
.NET configuration beside the executable. Folder changes copy and verify data
and retain the original archive. The destination data folder must be empty.

Normal Windows uninstallation keeps data. **Settings → Data and folders →
Uninstall and delete data** also removes Nota's configured archive, profile,
private keys and associated caches after confirmation. External backups are
never searched for or deleted.

## WeSuite and WeMaps

Nota 1.2.0 shares a local profile and personal notes with WeMaps 0.2.0. Use
**More actions > Add to WeMaps** on a note, or add a map node to Nota from WeMaps.
Text, images, quotations and completion state stay linked in both apps. Neither
app needs the other to be installed or running; edits arrive when it next opens.
Network conversations stay private to Nota.

The shared workspace defaults to `%LOCALAPPDATA%\WeSuite`, with separate
`profile`, `notes`, `maps`, `shared` and `apps` folders. The first compatible launch
copies a closed legacy archive to `notes/conversations`, verifies the copy and
keeps the original. Portable and explicitly selected data locations remain in use.
Conflicting edits preserve both versions. Notes referenced by maps are protected
from automatic cleanup. See [the WeSuite guide](docs/wesuite.md).

Uninstalling Nota does not erase the shared profile, note records or map
attachments used by other WeSuite apps.

## Updates

Nota checks the latest public GitHub release at startup. The **release title**
sets the version; a commit or tag alone does not publish an update. Stable releases
must point to a commit in `main`. Downloads are checked against GitHub's SHA-256
digest, extracted into staging and applied by a separate helper. Failed startup
restores the previous binaries. Notes, images and settings remain in place.

The sidebar footer shows the installed version, release-note info button,
progress, update status and retry action. Clicking the version checks again.
The app stays usable offline. No GitHub token is embedded in the app.
See the [release workflow](docs/aggiornamenti.md).

## Sharing and integrations

Connect Codex and Claude explicitly in **Settings → Integrations**. Nota detects
Store packages and common installation paths; a manual executable path is also
available. Both integrations request an immediate send to the open chat. Teams
is always offered and prepares a complete **draft** in the open Teams chat.
Outlook and other apps use the Windows share panel.

Sharing includes text, quoted content, completed-note markers and images. Existing
drafts are preserved. Automation runs on a separate STA thread, with visible
progress, cancellation and a bounded wait. Nota verifies the draft before sending
and invokes Send at most once. “Send requested” is not a delivery receipt from the
external app. Accessibility support depends on that app's installed version.

## Local conversations

Local chat discovery starts **off**. Enable it on both PCs and choose a profile
name and picture. Nota creates conversations for discovered users on the same
private subnet. Personal chat names are local aliases. Groups contain 3–16 people,
with membership fixed at creation; each participant receives a direct copy.

UDP multicast discovers peers. Messages use mutually authenticated TLS 1.2 with
identity fingerprints remembered at first contact. The fingerprint can be
compared in Profile and the contact menu. Offline messages stay in a persistent
per-recipient queue. Retries reuse stable message IDs and do not duplicate content.

Only your messages show receipts: gray clock (queued), gray paper plane (saved by
all recipients), accent-colored eye (seen by all). Read receipts require visible
messages in the active window. Other people's messages are always on the left and
cannot be edited. Editing or deleting a previously shared message remains local
in this version; pin/unpin is synchronized. Typing indicators send no draft text.

See [local chat architecture and limitations](docs/chat-locali.md).

## Data and retention

| Path within the data folder | Contents |
| --- | --- |
| `archivio.json` | Chat index, order and pins |
| `impostazioni.json` | Appearance, language, integrations and preferences |
| `chat/<id>.nota` | Compressed, encrypted messages for one chat |
| `bozze/<id>.nota` | Separate compressed, encrypted draft |
| `immagini/*.nimg` | Encrypted attachments without lossy recompression |
| `profilo.json` | Local profile name, image and ID |
| `rete.json` | Known peers, groups and outgoing queue |
| `identita.bin` | DPAPI-protected certificate and private key |

Only changed files are rewritten, with transactional recovery and .bak copies.
Legacy archives migrate automatically. The active archive is still loaded into
memory. Back up the entire data folder while Nota is closed.

Conversations expire **7 days after creation**. Personal notes expire **14 days
after completion**, only when marked done. Presets are 1/3/7/14/30/60/90 days;
the deletion rules cannot be disabled. **Keep in chat** protects a local message;
pinned messages are protected for all participants. Removing protection does not
reset the age. Cleanup runs at startup and every minute, including orphan images
and internal backups, while preserving images referenced by drafts or quotes.

.nota files use GZip and Windows DPAPI for the current user. .nimg attachments
also use DPAPI; temporary decrypted images are cleaned at exit or after a crash.
The protection comes from Windows keys, not a custom extension or a secret in the
executable. Copying an archive to another PC does not make it readable by installing
Nota. A transferable password-protected export is not implemented. Indexes,
preferences and public profile/delivery metadata remain JSON without message text.

## Build and verification

Requires Windows, .NET Framework 4.8 and Windows SDK 10 metadata.

```powershell
./outputs/Nota/Compila.ps1 -ReleaseName '1.2.0'
./outputs/Nota/Pacchetto.ps1 -ReleaseName '1.2.0'
./tests/Verifica-UI.ps1
./tests/Verifica-WeSuite.ps1
./tests/Verifica-Release110.ps1
./tests/Verifica-Rete.ps1
./tests/Verifica-Aggiornamenti.ps1
./tests/Verifica-RiavvioAggiornamento.ps1
```

Builds regenerate icons and run model tests. Packaging creates setup, portable
and update assets in outputs/Nota/dist. UI tests render synthetic WPF content
offscreen. Native focus, tray and restart tests use a separate Win32 desktop that
is never displayed. Network tests use loopback TLS. Tests do not send real messages
to Codex, Claude, Teams or another user's PC. A physical Full HD/4K mode switch and
two-PC LAN behavior still require hardware validation.

work/, binaries, personal archives, drafts and images are ignored by Git.
Bundled OpenAI, Claude and Teams marks belong to their respective owners.
