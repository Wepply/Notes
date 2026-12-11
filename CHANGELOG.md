# Changelog

## 1.2.0 — 2026-12-11

- Local WeSuite profile and bidirectional personal-note integration with WeMaps 0.2.0.
- Add to WeMaps action; map nodes can appear in Nota even when Nota was not running.
- Shared text, images, quotations and completion state, preserving existing chat
  identities, private network conversations and trust keys.
- Verified legacy archive migration into WeSuite, retaining the original archive
  and honoring portable or explicitly configured data locations.
- Conflict copies, map-reference retention protection, undo-safe deletion and
  re-sharing of previously removed notes.
- Change-aware refresh that preserves the active composer and caret, defers during
  note editing and saves locally when shared storage is temporarily unavailable.
- Canonical Wepply/Notes update source and preservation of the shared workspace
  through update and rollback.

**Upgrade note:** 1.0.0/1.1.0 require a one-time manual installation after the
repository transfer. Their older URL validation rejects the new owner's assets.
Later updates use the corrected repository automatically.

## 1.1.0 — 2026-12-04

- Per-monitor DPI awareness and layout invalidation after display or scale changes.
- Release-note info button beside the version; update feedback stays in the sidebar.
- Italian and English UI, selected during setup or in Appearance settings.
- Responsive sharing with visible progress, cancellation and a timeout; broader
  editor/send-control detection for Codex, Claude and Teams, preserving existing drafts.
- Local chat recovery after network changes/resume, bounded connections, validated
  delivery receipts and automatic fallback when the preferred TCP port is occupied.
- Image picker with thumbnails, folder shortcuts and clear multiple-selection actions.
- Consistent vector settings icon, placed immediately before window controls.
- Tray menu closes on dismissal, outside activation or a second right-click.
- English repository documentation and release workflow labels.

## 1.0.0 — 2026-12-04

First public release. Public version numbering replaces earlier internal 4.x builds.

- Local personal chats with text, images, quotes, tasks, pinning and bulk actions.
- Native dark/light themes, customizable colors, compact window and transparent
  taskbar mode with a collapsible logo and unread previews.
- Optional encrypted local conversations, groups, profiles and delivery/read receipts.
- Codex and Claude sharing, complete Teams drafts and the Windows share panel.
- Per-user setup, portable package, configurable folders and encrypted local archives.
- Automatic updates from public GitHub releases with verified downloads and rollback.
