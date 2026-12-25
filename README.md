# Sanctuary Overhauled Lobby

An overhaul of the multiplayer lobby for **Sanctuary: Shattered Sun**, with a compact interface, configurable match presets, mod management, unit restrictions, and host controls.

**Latest version: [v1.2.026](https://github.com/Killercat4444/Sanctuary-Overhauled-Lobby/releases/tag/v1.2.026)** | [Download installer ZIP](https://github.com/Killercat4444/Sanctuary-Overhauled-Lobby/releases/download/v1.2.026/SanctuaryOverhauledLobby-v1.2.026.zip)

![Lobby overview with player slots, faction and commander selection, map preview, chat tabs and match settings](docs/screenshots/lobby-overview.png)

## Download and install

| Requirement | Supported build |
| --- | --- |
| Sanctuary: Shattered Sun Playtest | 0.0.1.23 (Steam build 27277067) |
| Remmy's Mod Manager | [0.18.0 (Standalone ZIP)](https://github.com/Remmyboy/sanctuary-mods/releases/download/ModManager-0.18.0/ModManager-0.18.0-Standalone.zip) |
| Mod API | 1.11.0 |
| Mod Loader | 1.5.0 |

Use Lobby v1.2.026 with Playtest 0.0.1.23 and Remmy 0.18.0. For Remmy 0.17.1, use Lobby v1.2.021.

1. Download the installer ZIP from [Releases](https://github.com/Killercat4444/Sanctuary-Overhauled-Lobby/releases).
2. Extract the entire ZIP and close Sanctuary.
3. Run `installer.bat` and confirm your game folder. The installer backs up replaced files and verifies the installation.
4. Open Sanctuary and enable the lobby plugin in Remmy's Mod Manager.

**Manual installation:** Merge the extracted `SanctuaryMods` folder into the game engine folder beside `Sanctuary.exe`. Follow the included `README.txt` for upgrading from older versions. Existing personal presets and settings are preserved, and are not included in the download.

### AI controls for hosts

Choose a personality next to **Fill AI**, then click **Fill AI**. The list comes from the game and includes AI-Uveso when installed. **Game default AI** uses Sanctuary's usual selection. Existing players keep their settings.

To change existing AI players, open **Edit All AI Settings**. Pick the values you want to apply and leave the other fields on **Keep**. For example, you can change every AI's difficulty while keeping each personality, unit limit and economy setting. Select **Apply to All** and wait for the lobby to confirm the updates before starting the match.

### Spawn markers and Auto Teams

The lobby reads map coordinates consistently across regional settings. If you saw “Spawn locations unavailable” on The Forge, install this update and keep your usual Windows language and number format.

The host can select **Overhauled** in Match Settings to enable synchronized gameplay features. In **Vanilla Lobby**, the gameplay checkbox clears automatically when no unit restrictions require it. The personal lobby interface stays active.

## Features

### Lobby presets

- Save, load, rename, update and delete custom match setups.
- Save factions (including modded factions), commanders, teams, Auto Teams, enabled match mods and their options, and unit restrictions.
- Save each AI's personality/implementation, difficulty, unit cap, economy and build multipliers and ramp, expansion/outpost settings, movement layers, and color.
- Presets are marked **Modded** where applicable. Yellow warning triangles flag missing mods, unavailable AI implementations or settings that older presets did not capture.
- Hover over a warning icon to see the issue; hover over the preset itself for a detailed summary of its configuration.
- If a required mod is missing, cancel or continue with the remaining available configuration. Missing faction choices use the supported fallback, and unavailable AI implementations use the native default.
- If additional match mods are currently enabled, choose which to keep in a scrollable checklist. Unchecked mods are disabled when loading the preset; Check All and Uncheck All are available.
- Presets are stored locally and are not distributed with the mod.

![Preset dropdown showing Modded labels, yellow warning icons and a tooltip for an older preset](docs/screenshots/preset-warnings.png)

### Match mods and player compatibility

- Integrated Match Mods panel synchronized with Remmy's Mods menu. Hosts can enable or disable gameplay mods and access supported mod settings.
- Per-mod **automatically enable when hosting a new lobby** preference, defaulting off.
- Hosts may select gameplay mods even before other players install them. Compatibility messages identify the affected player and missing mod; incompatible required gameplay mods prevent match start until resolved.
- Refresh button rechecks the selected gameplay mods and player compatibility after a player fixes a problem or rejoins.
- Separate local client-mod list with individual toggles and settings where supported. Client-only mods are not required on every PC and do not block the match for being absent.
- Optional, voluntary client-mod reporting to the host is self-reported and unverified. It is not an anti-cheat check.

![Match Mods panel separating synchronized gameplay mods from locally installed mods](docs/screenshots/match-mods.png)

![Per-mod settings with an automatic enable preference and a supported mod-specific option](docs/screenshots/mod-settings.png)

### Unit restrictions

- Quick switches for **No Air, No Land, No Naval and No Nukes** in Match Settings, plus No Experimentals in the full browser.
- Expanded browser with faction-icon tabs for vanilla and installed modded factions, readable unit type and tier, unit names, icons, search and grouping by unit category.
- Toggle individual units, whole categories, tiers or factions. DYCOM's Uber Engineer appears with its parent faction.
- Quick and detailed restrictions stay synchronized. Draft selections are applied only when you press Confirm; Back discards edits and Reset clears the draft restrictions.
- Open the browser without enabling restrictions. Selecting actual restrictions activates the synchronized gameplay component when applied.

![Quick unit restriction buttons in Match Settings](docs/screenshots/quick-restrictions.png)

![Full unit restriction browser with faction tabs, search, icons, unit roles and Confirm/Back controls](docs/screenshots/unit-restrictions.png)

### Lobby interface, host and personal controls

- Compact player roster with faction and commander icons, map preview, team assignment and ready status.
- **Vanilla Lobby** mode keeps the personal UI, presets and host tools with stock lobby rules. **Overhauled Lobby** mode adds independent colors and expanded commander controls; all players need the matching build when synchronized features are selected.
- Host controls to move or swap players, assign teams, kick players, automatically assign teams, and fill or remove AI in bulk. Random faction/commander choices are handled at launch.
- Personal settings for two favorite colors, preferred faction and preferred commander.
- Separate **Chat** and **Systems** tabs keep lobby changes and warnings out of player conversation. Player names use their current lobby colors, including earlier messages when colors change; system changes report the relevant differences instead of repeating the complete configuration.
- Improved native menu integration, footer button placement (Leave on the left), scrolling, loading transitions and lobby interaction.

![Personal settings for favorite colors, faction and commander](docs/screenshots/personal-settings.png)

## Known limitations

- Modded maps: player-position markers may appear in the wrong places on the map preview; Auto Teams does not work on modded maps.
- Supports up to eight players.
- Some private integrations are tied to the specified game, Mod API and Mod Manager builds. Other builds may disable unsupported features.
- The installer and lobby passed offline checks and initial in-game testing. Full multiplayer verification is still pending.
- DYCOM and other mods shown in screenshots are examples, not bundled dependencies.

## Credits

The Unit Restrictions manager is a modified version of [Remmyboy's Unit Restrictions mod](https://github.com/Remmyboy/sanctuary-mods).

## Report an issue

Open an [issue](https://github.com/Killercat4444/Sanctuary-Overhauled-Lobby/issues/new) and include your Sanctuary, Mod Manager, and lobby versions, the lobby mode, and steps to reproduce. Remove personal information from any logs or screenshots before posting.

## Build and contribute

The C# plugin is in [src](src/), and the manifest and Lua hooks are in [package](package/SanctuaryOverhauledLobby/). See [CONTRIBUTING.md](CONTRIBUTING.md) for build instructions and [CHANGELOG.md](CHANGELOG.md) for version history.

The mod source is available under the [MIT license](LICENSE). Game and dependency binaries are supplied by your local Playtest installation.
