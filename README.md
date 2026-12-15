# Zetori

Zetori is a Gorilla Tag client mod for PC. Track your progress, edit replays
and run broadcasts from the desktop or in VR.

Fan-made; not affiliated with or endorsed by Another Axiom. Use requires permission under the
[license](LICENSE).

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (x64) into your Gorilla Tag folder and start the game once.
2. Download `Zetori-<version>.dll`, `FluxUI.dll` and `FluxUI.VR.dll` from the [latest release](https://github.com/g3nn3sis/Zetori/releases/latest) and place them together in `Gorilla Tag\BepInEx\plugins\Zetori\`. Remove older Zetori DLLs.
3. Start the game. Press `Esc` for the desktop panels, or double-press the left controller's `X` button for the VR panel.

Each release targets the game version current at publication. After a game update, check for a
newer Zetori release if something breaks. The plugin DLL includes all supporting assets.

## Features

- **My Profile:** records, badges and recent sessions update as you play.
- **Wardrobe:** open **Your Player → Wardrobe** and expand a category. Drag the preview to rotate it, or right-click a two-sided item to choose a hand. The arrow minimises the window. Select Wardrobe again to close it; in the headset it opens as a larger page, and **Back** returns to Your Player.
- **Performance:** check frame times, 1% lows and recent stutters.
- **Community:** share private room invites, pin players for the session and preview or share colour and overlay presets.
- **Cameras:** first-person and orbit spectating, freecam, automatic or manual camera webs, and a handheld VR camera with saved spots and player tracking.
- **Overlays:** nametags, minimap, leaderboard, two-team scoreboard and timer, kill feed, and closest-lava distance.
- **Replay Studio:** record players, cosmetics, voices and world state. Watch a highlight reel, loop a shot or save a trimmed replay with its camera path.
- **Photos:** 4K captures with a scene, transparent cutout or chroma-key background.
- **Room tools:** saved rooms and tag management for any infection room you host, plus player details, mute/report controls, voice volume and session stats in the VR panel.
- **Voice and soundboard:** have typed or dictated text spoken, or play your own WAV, MP3 and OGG files, to the room through your mic while you keep talking.
- **Customisation:** desktop and VR panels, HUD layout editing, themes, keybinds, presets, time/weather controls, and Discord Rich Presence.
- **Fun features:** flip, spin and pose your own player for the whole room to see. Desktop only, in private rooms and modded lobbies.

Optional cheat alerts flag unusual behaviour; signals are hints, not proof of cheating.
Hover over desktop settings or point at VR controls for help. Dots mark panels you haven't
opened yet, and one-off tips, on screen or in your headset, point out features when they would
help; turn both off with Feature Hints in the Interface panel. Use the Keybinds panel for the
full control list and the Presets panel to save a setup.

## Essential controls

| Input | Action |
| --- | --- |
| `Esc` | Show or hide desktop panels |
| `/` | Search panels and settings |
| `0` / `1`–`9` | Spectate yourself / another player |
| `[` / `]` | Previous / next player |
| Hold right mouse + `WASD` | Fly in Freecam; `Space` / `Left Shift` moves up / down |
| `F6` | Edit HUD positions and sizes |
| `P` / `,` / `.` | Pause replay / step back / step forward |
| `F7` / `F8` / `F9` | Add recording marker / save clip / take photo |
| `Ctrl` + `Z` | Undo a setting change |
| Double-press left `X` / right `A` | Toggle VR panel / camera tablet |

In VR, touch controls to use them and grip the panel handles or camera side bars to move them.
Tap **SAVE SPOT** on the tablet to save its position and angle. In **Panel → Home Shortcuts**, pin up to three controls or choose **Context** for a shortcut that follows your activity.
Freecam and WASD flight are desktop-only.

## Saved files

Local records live in `Zetori\Profile.bin`.
Sharing a look or backing it up to personal OneDrive includes only colours and HUD styles.

Settings and presets live in `Gorilla Tag\Zetori\Configs\`; settings autosave by default.
Replays and clips are in `Zetori\Replays\`, photos in `Zetori\Photos\`, and camera webs in
`Zetori\Webs\`, all under the game folder. Soundboard files are in `Zetori\Soundboard\`.

## Troubleshooting

- **No panels:** check `BepInEx\LogOutput.log` for `Zetori` and confirm the DLL is under `BepInEx\plugins\`.
- **Camera does not move:** check the log for `The game's shoulder camera was not found`; a game update may require a newer release.
- **No Discord presence:** keep Discord running and turn on Discord Presence in General; presence appears within about 30 seconds.
- **Other problems:** [open an issue](https://github.com/g3nn3sis/Zetori/issues/new/choose) with `LogOutput.log`.

## Build from source

Requires Windows, Gorilla Tag with BepInEx 5, and a .NET SDK that can build `net48`.
Set `GamePath` in `Directory.Build.props` if your game is outside the default Steam location.

```powershell
dotnet build .\Zetori.csproj -c Release --nologo
```

See the [FluxUI integration guide](docs/FluxUI.md) for reusing the controls in another mod.

The build copies the versioned DLL into the game's `BepInEx\plugins\Zetori\` folder.
See [the integration guide](docs/integrations.md) for read-only access from another BepInEx plugin,
[CONTRIBUTING.md](CONTRIBUTING.md) for contribution and release steps, and
[CLAUDE.md](CLAUDE.md) for development guidance.

## License

[Zetori Source-Available License](LICENSE): permission is required to use, run, modify or
redistribute Zetori. This is not an OSI-approved open-source license. Bundled Discord RPC code
has its own [MIT license](External/DiscordRPC/LICENSE); see [third-party notices](THIRD_PARTY_NOTICES.md).
