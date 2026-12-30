# Working in Zetori

Zetori is a BepInEx plugin for Gorilla Tag (Unity) for spectating, casting, replays and graphics, on desktop and in VR.
It targets `net48` and builds to one `Zetori-<version>.dll`. Code style, component lifecycle, verification and release steps are in
[CONTRIBUTING.md](CONTRIBUTING.md); read it before editing.

## Workflow

- The game cannot be launched from here. Preserve behaviour you cannot verify, and say what still needs testing in game.
- Build after every change: `dotnet build Zetori.csproj -c Release`. Warnings are errors. It copies the DLL into the game folder set by
  `GamePath` in `Directory.Build.props`.
- Run `python Tools/verify.py` before calling code work done and before committing. Report checks you could not run. Never bypass hooks or weaken checks.
- Add a regression test for each bug that can be reproduced without a Unity scene.
- Preserve uncommitted work you did not make. Commit directly on `master`, with no feature branches.
- Never add `Co-Authored-By` or other AI attribution to a commit message.
- Do not modify `External/`.

## Layout

A feature lives in its own folder with its components, data and Harmony patches. Namespaces mirror folders: `Zetori.<Folder>.<Sub>`.
Name a folder after what it holds, never after a type inside it or a .NET or Unity namespace.

| Folder | Holds |
| --- | --- |
| `Base/` | Plugin start-up, component host, logging, `Config/` (settings, presets, key binds) |
| `Shared/` | Helpers no single feature owns; look here before writing one |
| `Functions/` | Which features desktop and headset each get |
| `Player/`, `History/`, `Cheats/`, `TagManager/`, `NameTags/` | Players, rooms, cheat alerts, tagging, nametags |
| `GameCamera/` | Camera modes, webs, framing, transitions, VR tablet, `Vr/Preview/` (headset menus on desktop) |
| `Replay/` | Recording, playback, camera paths, library, export |
| `AutoRef/` | Automatic referee; `Rules/` has no Unity types |
| `Hud/` | Canvas overlays, their styles and the layout editor |
| `Mic/`, `Obs/`, `DiscordRichPresence/` | Soundboard and speech, OBS, Discord |
| `Zfx/Shaders/`, `Zfx/Effects/`, `Sky/`, `World/`, `SavedLooks/`, `Previews/` | Lighting, effects, skies, time and weather, saved looks, preview photos |
| `UI/Panels/` | What every panel draws; no panel code goes in feature folders |
| `UI/Desktop/` | Desktop UI: `App/` (default), the separate Panels windows, and `Workspace/`, the IMGUI framework under both |
| `UI/InGame/` | Headset panel and its side panels |
| `Updates/`, `Integrations/` | Updater and What's New, public API for other plugins |
| `Tests/Zetori.Tests/` | xUnit tests; folders mirror the code |
| `Tools/` | Verification, shader project, asset scripts, the DiscordRPC build |

## Saved data

- Never rename a config section or key, a `PanelId` member or a `HintCatalog` id. Users have them saved.
- User settings are bound in `CasterConfig.Bind`. Removing a binding deletes its saved value from the config and every preset.
- Undo and Restore Defaults skip the sections in `SettingsHistory` and the font name.
- When a ZFX preset's values change, add the old ones to `FormerPresets` and check `ZfxSettings.Upgrade`. A new `ZfxControl` also needs a
  value in `ClassicLook`.
- New recording data must be handled by both the replay format and `RecordingJournal`.

## Adding things

- **Component:** subclass `ObjectComponent`. It is found by reflection and runs without registration, even unfinished.
- **Panel:** `PanelId`, its entries in `PanelCatalog`, `PanelContent`, `PanelSettings` and `AppMap`, an SVG in `Resources/Icons/Panels/`, and
  `InGameHomeTabs` unless it is desktop-only.
- **Control:** a new `IPanelSurface` member needs `Panel`, `InGameSurface` and `SearchSurface`. Follow each setting with `panel.Hint(entry)`.
  Ask with `panel.Confirm` before deleting or replacing saved data.
- **Key bind:** `KeyBinds.All`, with its `KeyTopic` and `KeyScope`.
- **Toast topic:** `ToastTopic`, a setting, a case in `Toast.Setting` and a control in Notifications.
- **HUD style:** `HudStyle`, `HudStyles` and each overlay's `Create`, which otherwise falls back to Broadcast.
- **Shader:** add it to the load list in `ShaderLibrary` and `BundleBuilder`, then run `python Tools/build-shaders.py`; run that after any shader change. One the
  desktop UI needs goes in the small interface bundle, because the main one takes half a second to load.
- **ZFX or sky preset:** a photo in `Resources/Previews/`.
- **Asset:** an `<EmbeddedResource>` in `Zetori.csproj`.
- **Tested file:** list it, and any new dependency, in `Tests/Zetori.Tests/Zetori.Tests.csproj`.

## Pitfalls

- IMGUI: what a window draws must not change between a Layout event and the next one. Queue changes with `DockUI.Later`, and call
  `PanelWindow.Settle` before a clip area, scroll view or texture.
- Search draws every panel with nothing showing, so draw methods must be safe to run at any time and have no side effects.
- App styling sits behind `Theme.Gloss` and `Style.Gloss`. Anything outside that check also changes Panels.
- `SelectedPlayer` and `LocalRig` can be null, and `ActiveRigs` starts empty. Check Unity objects before use.
- Look up internal game types with `GameTypes.Find`; `AccessTools.TypeByName` froze start-up.
- Create audio clips with `AudioClipSamples.Create`. A PCM reader callback leaks its sound into the game's voice buffers.
- Anything that moves in the picture steps with `PictureClock.Step`, or it runs at the wrong speed in exported video.
- Effects use `EffectDice`, never `UnityEngine.Random`, and find an effect's owner with `EffectHome`, never `transform.parent`.
- The headset has its own ZFX route. Repeat changes to `ZfxLighting.hlsl` or `ZfxFinish.hlsl` in `ZfxHeadset.hlsl`.
- Find camera shots with `ShotScout`, never from positions stored per map; maps change every season.
- Drawing and input code checks `LoadingScreen.Showing`, because components already run behind it.
