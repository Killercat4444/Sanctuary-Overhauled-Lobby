# Changelog

## 1.2.026 - 2026-12-25

- Added a personality dropdown beside Fill AI. Pick any installed AI personality for newly filled slots or keep the game default.
- Added Edit All AI Settings. Hosts can change any of 13 settings across existing AI players and keep individual values for the rest.
- The lobby waits for each settings change to synchronize and stops the batch if a player joins or replaces an AI.

## 1.2.025 - 2026-12-25

- Fixed a loading hang when starting matches with Random factions or commanders, including AI added with Fill AI. The host now decodes Sanctuary's compressed Start message and prepares the full roster before loading.
- Added a check for out-of-sync slots so the host can retry Start from the lobby. Player and observer changes now use the same native message decoder.

## 1.2.024 - 2026-12-25

- Fixed spawn parsing on systems with a decimal comma. Valid maps now supply coordinates for the lobby's player-colour markers and Auto Teams.
- Tested The Forge offline under eight regional settings. All eight spawns loaded and all three team policies returned the same assignments across regions. Live multiplayer verification is pending.

## 1.2.023 - 2026-12-25

- Corrected Random faction/commander match-start failure by freezing the validated roster through native launch, preserving concealment and explicit choices.
- Still requires Remmy 0.18.0 and Mod API 1.11.0.
- Offline checks: 19,972 managed references, 64 launch contracts and 77 Random rules/cache tests passed. Live multiplayer verification pending.

## 1.2.022 - 2026-12-25

- Updated compatibility for Remmy Mod Manager 0.18.0 and Mod API 1.11.0 (Mod Loader 1.5.0), on Playtest 0.0.1.23.
- Restored compatibility with updated lobby and mods interfaces; select only the active Mods page during hot reload and preserve native launch validation.
- Presets and personal settings are preserved on upgrade.

Offline compilation, managed member resolution, and launch, revision, client-toggle and integrated restriction checks passed. Two historical restriction fixture assertions remain unresolved; full in-game and multiplayer acceptance is pending.

## 1.2.021 - 2026-12-23

- Requalified against Playtest 0.0.1.23, Mod API 1.10.1 and Mod Loader 1.5.0.
- Presets now save match configuration, AI implementation, difficulty, economy/build settings, AI colors, and restrictions. Missing or incomplete configurations show warnings.
- Redesigned restrictions: quick categories, faction tabs, names and role labels, unit icons, and Confirm/Back/Reset. DYCOM's Uber Engineer groups with DYCOM.
- Added a separate Systems chat tab, player chat colors and compatibility warnings; improved native lobby and footer layout.
- Improved mod settings and compatibility refresh; kept client-only mods distinct from required gameplay mods.
- New distribution ZIP follows the DYCOM 0.10 layout, with batch and manual installation; personal presets and settings are excluded.

Verified against the installed runtime; offline source and installer checks passed. Full multiplayer acceptance remains pending.

## 1.2.0

Initial public release for Sanctuary: Shattered Sun Playtest 0.0.1.21.1 and
Remmy's Mod Manager 0.17.0.

- Compact lobby layout with Vanilla and Overhauled modes.
- Built-in lobby presets, host slot and team controls, and bulk AI controls.
- Separate commander selection where supported and independent player colors in Overhauled mode.
- Category and individual-unit restrictions.
- Matching-build check before starting an Overhauled match.
- Windows batch installer with confirmation before overwriting an existing copy.
