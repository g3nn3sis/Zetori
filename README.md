# Zetori

Zetori is a Gorilla Tag client mod for PC, in the headset or on the desktop. Give the game
ray-traced light and new skies, film with a VR camera, record replays, or run a whole broadcast.

Fan-made; not affiliated with or endorsed by Another Axiom. Use requires permission under the
[license](LICENSE).

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (x64) into your Gorilla Tag folder and start the game once.
2. Download `Zetori-<version>.dll` from the [latest release](https://github.com/g3nn3sis/Zetori/releases/latest) and place it in `Gorilla Tag\BepInEx\plugins\Zetori\`. Delete any older Zetori DLL, including one directly in `BepInEx\plugins\`.
3. Start the game. The desktop panels open after loading; press `Esc` to hide or show them. In VR, double-press the left controller's `X` button for the VR panel.

Each release targets the game version current at publication. At launch Zetori checks GitHub for a
newer release: **Update** downloads it, verifies its SHA-256 and applies it after a restart, and
**Ignore** skips that version. The plugin DLL includes all supporting assets.

## Features

Zetori loads as separate **functions**. Pick how you play in the **Functions** panel (**Play in VR**,
**Play on Desktop**, **Cast**, **Create**, **Referee**, **Light** or **Everything**) or switch single
functions. What you leave off does not run, and its panels disappear.

- **[ZFX](docs/zfx.md):** ray-traced shadows, bounced light and reflections, mist, sun rays, bloom and full colour controls, on the game window and in the headset. Twelve presets are ready to use, and quality lowers by itself to keep your frame rate.
- **Skies:** painted skies with drifting clouds, stars and aurora that light the map to match. Pick one, let them follow the time of day, or add your own 360 degree panorama.
- **My Profile:** records, badges and recent sessions update as you play.
- **Wardrobe:** open **Your Player → Wardrobe** and expand a category. Drag the preview to rotate it, or right-click a two-sided item to choose a hand. The arrow minimises the window. Select Wardrobe again to close it; in the headset it is a card on the **You** tab that opens a larger page, and **Back** returns to where you came from.
- **Performance:** check frame times, 1% lows and recent stutters.
- **Community:** inspect worn cosmetics and ownership, save player colours, share room invites, pin players and share HUD looks.
- **Cameras:** first-person and orbit spectating, freecam, automatic or manual camera webs, and a VR camera with first-person, third-person, follow and handheld shots, saved spots and player tracking.
- **Overlays:** nametags, minimap, leaderboard, two-team scoreboard and timer, kill feed, and closest-lava distance.
- **AutoRef:** a voice referee for scrims that tracks teams, positions, timing, score and warnings.
- **Replay Studio:** record players, cosmetics, voices and world state. Watch a highlight reel, loop a shot or save a trimmed replay with its camera path.
- **Photos:** 4K captures with a scene, transparent cutout or chroma-key background.
- **Room tools:** hop public lobbies, select a map and mode, save room codes and manage tags in private infection rooms you host. The VR panel includes player details, mute/report controls and voice volume.
- **Voice and soundboard:** have typed or dictated text spoken, or play your own WAV, MP3 and OGG files, to the room through your mic while you keep talking.
- **Customisation:** desktop and VR panels, HUD layout editing, themes, keybinds, presets, time/weather controls, and Discord Rich Presence.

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
| `0` / `1`–`9` (`Shift` for 10–19) | Spectate yourself / another player |
| `[` / `]` | Previous / next player |
| Hold right mouse + `WASD` | Fly in Freecam; `Space` / `Left Shift` moves up / down |
| `F6` | Edit HUD positions and sizes |
| `P` / `,` / `.` / `F1` | Pause replay / step back / step forward / show or hide the timeline |
| `F7` / `F8` / `F9` | Add recording marker / save clip (needs Instant Replay or a recording) / take photo |
| `Ctrl` + `Z` / `Ctrl` + `Shift` + `Z` | Undo / redo a setting change |
| Double-press left `X` / right `A` | Toggle VR panel / camera tablet (with Stream From Camera on) |

In VR, touch controls to use them and grip the panel handles or camera side bars to move them.
Tap **SAVE SPOT** on the tablet to save its position and angle. In **Settings → Panel → Home Shortcuts**, pin up to three controls or choose **Context** for a shortcut that follows your activity.
Freecam and WASD flight are desktop-only.

See [room and inspector controls](docs/player-tools.md) for matchmaking limits and pointing in VR.

## Saved files

Local records live in `Zetori\Profile.bin`.
Sharing a look includes only colours and HUD styles.

Settings and presets live in `Gorilla Tag\Zetori\Configs\`; settings autosave by default.
Replays and clips are in `Zetori\Replays\`, photos in `Zetori\Photos\`, and camera webs in
`Zetori\Webs\`, all under the game folder. Soundboard files are in `Zetori\Soundboard\`, and your own
TTF or OTF fonts go in `Zetori\Fonts\`. Panoramas in `Zetori\Skies\` appear in the Skies panel.

## Privacy

In a room, Zetori sets a player property with its version that others in the room can read.
Discord Rich Presence is on by default; turn it off with Discord Presence in General.

## Troubleshooting

- **No panels:** check `BepInEx\LogOutput.log` for `Zetori` and confirm the DLL is under `BepInEx\plugins\`.
- **Camera does not move:** check the log for `The game's shoulder camera was not found`; a game update may require a newer release.
- **Game runs slower:** lower the quality in **ZFX**, pick the **Clear View** preset, or unload ZFX in **Functions**.
- **A panel is missing:** its function is not loaded. Turn it on in **Functions**, or search for it with `/`.
- **No Discord presence:** keep Discord running and turn on Discord Presence in General; presence appears within about 30 seconds.
- **Other problems:** [open an issue](https://github.com/g3nn3sis/Zetori/issues/new/choose) with `LogOutput.log`.

## Build from source

Requires Windows, Gorilla Tag with BepInEx 5, and a .NET SDK that can build `net48`.
Set `GamePath` in `Directory.Build.props` if your game is outside the default Steam location.

```powershell
dotnet build .\Zetori.csproj -c Release --nologo
```

See the [UI guide](docs/UI.md) for UI development and [the ZFX guide](docs/zfx.md) for rebuilding the shaders.

The build copies the versioned DLL into the game's `BepInEx\plugins\Zetori\` folder.
See [the integration guide](docs/integrations.md) for read-only access from another BepInEx plugin,
[CONTRIBUTING.md](CONTRIBUTING.md) for contribution and release steps, and
[CLAUDE.md](CLAUDE.md) for development guidance.

## License

[Zetori Source-Available License](LICENSE): permission is required to use, run, modify or
redistribute Zetori. This is not an OSI-approved open-source license. Bundled Discord RPC code
has its own [MIT license](External/DiscordRPC/LICENSE); see [third-party notices](THIRD_PARTY_NOTICES.md).
