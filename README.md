# Zetori

Zetori is a Gorilla Tag client mod for PC, in the headset or on the desktop. Give the game
ray-traced light and new skies, film with a VR camera, record replays, or run a whole broadcast.

Fan-made; not affiliated with or endorsed by Another Axiom. Official releases are
free to use under the [license](LICENSE).

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (x64) into your Gorilla Tag folder and start the game once.
2. Download `Zetori-<version>.dll` from the [latest release](https://github.com/g3nn3sis/Zetori/releases/latest) and place it in `Gorilla Tag\BepInEx\plugins\Zetori\`. Delete any older Zetori DLL, including one directly in `BepInEx\plugins\`.
3. Start the game. The desktop panels open after loading; press `Esc` to hide or show them. In VR, double-press the left controller's `X` button for the VR panel.

Each release targets the game version current at publication. At launch Zetori checks GitHub for a
newer release: **Update** downloads it, verifies its SHA-256 and applies it after a restart, and
**Ignore** skips that version. The plugin DLL includes all supporting assets.

## Features

Zetori checks whether you are in a headset and loads what fits, with nothing to set up. On **Desktop**
you get the full panels, WASD flight, freecam and every casting tool. In **VR** you get the headset
panel, the camera tablet and in-view notifications, with simpler pages for the same features. Each can
have its own default preset, and the desktop panels still open on the game window while you play in VR.

**Simple or Advanced:** new installs start in Simple, which puts plain steps and ready-made choices first and hides
a few rarely used settings. The **Mode** switch is at the bottom of the Home panel (the Room page in VR). Switching
resets nothing.

- **ZFX Shaders:** real sun, moon, sky and lamp light in place of the light painted into the map, real detail on snow, rock, bark and wood, light that bounces around the whole map, ray-traced shadows and reflections, mist, sun rays, bloom and full colour controls, on the game window and in the headset. Eleven presets are ready: Natural, Natural Classic with the former light, Clear View for ranked play, and eight scenes with their own hour and sky, from First Light to Milky Way. Quality lowers by itself to keep your frame rate.
- **ZFX Effects:** realistic fire, snowballs, water, lava, sparks, dust, rain, snow and smoke in place of the game's own. Fires, tags and fireworks light the map, tagged players turn to lava, stone or ice, rain splashes where it lands and hands leave prints in snow. Turn **Realistic** off for any group to keep the game's look, change its amount, size, speed, brightness and colour, or hide it. Cosmetics are left alone, and only your screen changes.
- **Skies:** **Day & Night** moves a live sun across the sky with the game's clock, through sunset into nights with their own stars, galaxy and moon. Or pick a painted sky, or add your own 360 degree panorama.
- **Look presets:** save your ZFX and Skies settings together in the **Look Presets** panel and switch between them. Main presets leave both alone.
- **Wardrobe:** open **Your Player → Wardrobe**, pick a category and drag or scroll sideways to browse. Click a cosmetic to wear it, and choose a hand for two-sided ones. Drag your player to turn it and double-click to face it forward. The arrow minimises the window. Select Wardrobe again to close it; in the headset it is a card on the **You** tab with a 3D mirror beside it, and **Back** returns to where you came from.
- **Headset side panels:** the left one previews the page you are on. The right one keeps your gorilla, outfits, mic mode and colour in reach. Turn either off under **Settings → Panel**.
- **Performance:** check frame times, 1% lows and recent stutters.
- **Cameras:** first-person and orbit spectating, freecam, automatic or manual camera webs, and a VR camera with first-person, third-person, follow and handheld shots, saved spots and player tracking.
- **Overlays:** nametags, minimap, leaderboard, two-team scoreboard and timer, kill feed, and closest-lava distance.
- **AutoRef:** a voice referee for scrims that tracks teams, positions, timing, score and warnings.
- **Replay Studio:** record players, cosmetics, voices and world state. Watch a highlight reel, loop a shot or save a trimmed replay with its camera path.
- **Creator tools:** a replay library, a keyframe camera path editor, transitions, vertical framing and letterbox, a replay voice mixer and audio ducking.
- **Video export:** render replays to MP4 or PNG sequences. The first MP4 render downloads FFmpeg if needed.
- **OBS control:** record, stream and switch scenes in OBS Studio from inside the game.
- **Room tools:** join or hop public lobbies on the loaded map, save room codes and manage tags in private infection rooms you host. The VR panel includes player details, mute/report controls and voice volume.
- **Voice and soundboard:** have typed or dictated text spoken, or play your own WAV, MP3 and OGG files, to the room through your mic while you keep talking.
- **Two desktop UIs:** one **App** window with a live view, a bar of players and cameras on every page and a button that folds it down to that bar, or separate **Panels**. Switch under **Interface → Desktop UI**.
- **Customisation:** desktop and VR panels, HUD layout editing, themes and desktop panel styles, optional window features (tabs, close and pin buttons), keybinds, presets, time/weather controls, and Discord Rich Presence.

Optional cheat alerts in the headset flag unusual behaviour; signals are hints, not proof of cheating.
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
| `F7` | Add a marker while recording |
| `Ctrl` + `Z` / `Ctrl` + `Shift` + `Z` | Undo / redo a setting change |
| `F8` | VR Preview: try the headset menus on desktop with the mouse |
| `F9` | Open or close the VR tablet over the current camera, used with the mouse |
| `F10` | Open or close the camera tablet in VR Preview |
| Double-press left `X` / right `A` | Toggle VR panel / camera tablet (with Stream From Camera on) |

In VR, touch controls to use them and grip the panel handles or camera side bars to move them.
Tap **SAVE SPOT** on the tablet to save its position and angle. In **Settings → Panel → Home Shortcuts**, pin up to three controls or choose **Context** for a shortcut that follows your activity.
Freecam and WASD flight are desktop-only.

## Saved files

Settings and presets live in `Gorilla Tag\Zetori\Configs\`; settings autosave by default.
Replays and clips are in `Zetori\Replays\` and camera webs in
`Zetori\Webs\`, all under the game folder. Soundboard files are in `Zetori\Soundboard\`, and your own
TTF or OTF fonts go in `Zetori\Fonts\`. Panoramas in `Zetori\Skies\` appear in the Skies panel,
and look presets are in `Zetori\Looks\`. Rendered videos go to `Videos\Zetori\`.

## Privacy

In a room, Zetori sets a player property with its version that others in the room can read.
Discord Rich Presence is on by default; turn it off with Discord Presence in General.
The OBS connection is off by default, stays on this computer unless you confirm another address, and keeps its
password encrypted.

## Troubleshooting

- **No panels:** check `BepInEx\LogOutput.log` for `Zetori` and confirm the DLL is under `BepInEx\plugins\`.
- **Camera does not move:** check the log for `The game's shoulder camera was not found`; a game update may require a newer release.
- **Game runs slower:** lower the quality in **ZFX Shaders**, pick the **Clear View** preset, or turn ZFX Shaders off.
- **WASD or Freecam is missing:** both are for Desktop and are hidden while a headset is active.
- **No Discord presence:** keep Discord running and turn on Discord Presence in General; presence appears within about 30 seconds.
- **Other problems:** [open an issue](https://github.com/g3nn3sis/Zetori/issues/new/choose) with `LogOutput.log`.

## Build from source

Requires Windows, Gorilla Tag with BepInEx 5, and a .NET SDK that can build `net48`.
Set `GamePath` in `Directory.Build.props` if your game is outside the default Steam location.

```powershell
dotnet build .\Zetori.csproj -c Release --nologo
```

See the [UI guide](docs/UI.md) for UI development.

The build copies the versioned DLL into the game's `BepInEx\plugins\Zetori\` folder.
See [CONTRIBUTING.md](CONTRIBUTING.md) for contribution and release steps, and
[CLAUDE.md](CLAUDE.md) for development guidance.

## License

[Zetori Source-Available License](LICENSE): you may install and use official releases,
including for streams and videos. Copying the code, making modified versions and reuploading
Zetori need permission. This is not an OSI-approved open-source license. Bundled Discord RPC code
has its own [MIT license](External/DiscordRPC/LICENSE); see [third-party notices](THIRD_PARTY_NOTICES.md).
