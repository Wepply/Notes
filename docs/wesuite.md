# WeSuite bridge

This development branch connects Nota to the separate WeMaps app. It is not part
of the published Nota 1.1.0 release and has not been installed over the live app.

The default workspace is `%LOCALAPPDATA%/WeSuite`. Personal note records, profile
and encrypted attachments are shared; maps, chat containers and app preferences
remain independently owned. Only personal chats are exported. The profile's name
and image are shared while existing chat IDs, device identity and trust keys stay
intact. `shared/Workspace.cs` is vendored verbatim from WeMaps (storage protocol 1).

On normal startup, if the original Nota archive is closed and the destination is
empty, the bridge copies and verifies it into `WeSuite/notes/conversations`, saves
the new data path, and retains the original. Existing destinations are never
merged or overwritten. `--data` bypasses this migration for test fixtures; combine
it with `--wesuite <root>` to select a synthetic shared workspace.

The message context menu gains **Add to WeMaps**. WeMaps can add nodes to Nota and
request opening the corresponding note. The integration locates compatible apps
through workspace registration, not hardcoded installation folders. Missing apps
do not block creation or editing of the shared records.

Changes in either app propagate through revision-checked shared records. A local
conflict is preserved as an additional saved note. Linked map references protect
notes from automatic retention. Removing a chat placement preserves a note still
referenced by maps. Image-only quotations and completion dates survive migration.

Verification:

```powershell
./outputs/Nota/Compila.ps1 -OutputPath ./work/Nota-next.exe -ReleaseName 1.2.0
./tests/Verifica-WeSuite.ps1
./tests/Verifica-UI.ps1
```

Tests use disposable data. No running installation is stopped, migrated or
replaced. The compatible Nota release must be published separately from WeMaps.

This candidate also uses the repository's canonical https://github.com/Wepply/Notes location for update asset validation after its transfer. Already installed older builds are unchanged.
