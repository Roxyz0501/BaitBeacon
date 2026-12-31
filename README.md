# Bait Beacon

An independent Dalamud plugin by Roxyz0501. Select a saved GatherBuddy Reborn Auto-Gather list, see the bait needed for its fish, and highlight matching bait in open inventory windows.

## Status

Public preview `1.0.0.6`. The tabs are Lists, Settings, Commands, Information, Language settings, and Support. In-game overlay placement and font coverage still require verification.

The plugin checks for list changes every three seconds. It reuses bait results when the selected items stay the same. Open inventory windows still update each frame. See [performance measurements](VALIDATION.md) and [settings and recovery tests](AUDIT_FIX_2026-10-22.md).

## Settings and recovery

Settings apply immediately and are saved only when changed, at 60-second intervals and on logout, normal shutdown or plugin disposal. The existing configuration file is retained; up to three valid previous versions are kept in its adjacent `.backups` directory. Corrupt primary files are preserved separately before recovery. A forced termination may lose changes since the last successful save (up to approximately 60 seconds).

Highlighting and saved-list reads pause after three consecutive failures, with three seconds between retries. The plugin retains the last valid list. Use **Reload** on Lists to restart reading, or **Retry** in the error notice to resume highlighting/saving. Settings save failures retry at 60-second intervals, then pause; shutdown makes at most one additional attempt for the same unsaved snapshot. An unreadable configuration at startup requires an explicit retry before it can be replaced. Saved-list input is limited to 8 MiB. No transaction history is recorded.

## Use

Enter `/baitbeacon` to open Bait Beacon. On **Lists**, select a saved list, check **Enable highlighting**, then open your inventory. You can toggle all markers on **Lists** or **Settings**. Settings also has separate switches for inventory, saddlebags and retainers.

The **Commands** tab describes `/baitbeacon` in the selected language. Click the copy icon on the right to copy the command without running it.

**Information** shows whether GatherBuddy Reborn is installed and loaded. Bait Beacon reads its `auto_gather_lists.json` without changing it. Saved lists remain available even when GatherBuddy Reborn is disabled.

Original GatherBuddy has gathering lists but no compatible Auto-Gather list file, so it is shown as informational and is not used as a source.

The bundled fish-to-bait data is a snapshot of all available upstream patch files on 2026-10-11. Mooch routes use the target fish's explicit initial bait when specified; otherwise they trace to the mooch source fish's bait. Predator fish bait is also included. Spearfishing items are skipped because they need no bait. Selected rod fish with an unresolved target or prerequisite bait route are listed as unknown; any known bait remains visible. GatherBuddy Reborn user-defined fish overrides are not read.

## Languages

The separate **Language settings** tab offers Japanese, English, German, French, Korean, Simplified Chinese, and Traditional Chinese. At first run, game language is preferred, then a supported Dalamud UI language, then English. The chosen language is saved and can be changed at any time without restarting. Game item names use the language data provided by the game. The separate **Support** tab uses the shared Roxyz0501 design and opens Ko-fi only when its button is clicked.

## Credits and data

The bundled fish and bait data comes from [GatherBuddy Reborn](https://github.com/FFXIV-CombatReborn/GatherBuddyReborn), maintained by The Combat Reborn Team. The derived data is distributed under the included Apache-2.0 license and NOTICE.

Optional support for Roxyz0501: [Ko-fi](https://ko-fi.com/roxyz0501).
