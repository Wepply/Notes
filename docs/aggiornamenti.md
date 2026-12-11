# Releases and automatic updates

Nota checks https://api.github.com/repos/Wepply/Notes/releases/latest
at startup without credentials. Commits and tags without a release do not trigger
updates. Releases must be public, stable, marked **Latest**, and tagged at a commit
in **main** history. The client also checks tag ancestry against main.

## Publishing

1. Commit and push verified changes to main.
2. Create a GitHub release with a tag such as v1.2.0 pointing to main. Use
   **1.2.0**, **v1.2.0** or **Nota 1.2.0** as the release title. The title determines
   the executable version; numbers must increase.
3. Publish as a stable Latest release. **Nota packages** builds the tag, runs
   checks and attaches Nota-Setup.exe, Nota-portatile.zip, Nota-update.zip
   and SHA256SUMS.txt.
4. Wait for the workflow to finish. Apps checking while assets are being built
   offer a retry; they never install an incomplete package.

Do not rename a distributed release: title and executable metadata must match.
Failed workflows can be rerun in Actions. To replace a bad release, publish a
higher version; the client does not downgrade. Public numbering starts at 1.0.0.
Earlier internal 4.x builds require a one-time migration/bootstrap to the public
version sequence; they cannot numerically update down to 1.x.

## Repository transfer

The repository now lives at `Wepply/Notes`. Versions 1.0.0 and 1.1.0 validate
package URLs against the previous owner. GitHub redirects the API, but the new
asset URL fails their validation. Install 1.2.0 manually once, preserving the
existing archive; subsequent updates use the canonical repository. No token or
change to download verification is needed.

## On the PC

The installed version, info button and update feedback are in the sidebar footer.
Click the version to check; click info for that version's release notes. The
startup check stays quiet unless an update is available. Downloads show progress.
Nota saves drafts, attachments and reading positions, waits for settings dialogs
to close and restarts in window, compact, bar or logo mode. A minimized app stays
in the background.

Failures show **Update Nota**. Click to retry, or right-click for the GitHub download
page. Offline operation continues normally. A failed release is not retried in an
automatic loop. An in-progress share delays update restart until it finishes.

Only HTTPS GitHub and approved asset hosts are accepted. Size and SHA-256 digest
come from the GitHub API. ZIP paths are allowlisted and ProductVersion must match
the release title. This relies on HTTPS and repository access; it is not Authenticode
signing. Packages contain only the executable, .NET configuration and guide.
Nota.settings.json and all personal data are excluded.

A helper waits for Nota to exit and backs up binaries under
%LOCALAPPDATA%\Nota\Updates\<id>\backup. It verifies startup, restores previous
files if needed and reopens Nota. Rollback covers binaries, not arbitrary future
data migrations; migrations must retain their own compatibility and backups.
Unrelated processes are never terminated.

GitHub Actions uses its temporary GITHUB_TOKEN only during publishing. No token
is bundled in Nota. A shared client token cannot be both usable and impossible
to extract; public releases avoid that requirement.

## Local checks

```powershell
./outputs/Nota/Pacchetto.ps1 -ReleaseName '1.2.0'
./tests/Verifica-Aggiornamenti.ps1 -CandidatePath ./outputs/Nota/dist/Nota.exe
./tests/Verifica-RiavvioAggiornamento.ps1 -CandidatePath ./outputs/Nota/dist/Nota.exe
```

The default development version is 1.2.0; commits do not automatically increment
it. Tests use synthetic metadata and folders. The restart check really launches
the helper and candidate on a never-displayed Win32 desktop, covering successful
startup and rollback. It does not publish releases or alter the active installation.
