# Working in Zetori

Instructions for an AI agent (or any new contributor) working in this repository. Read this
before changing code.

Shared agent workflow: @AGENTS.md
Contribution and verification rules: @CONTRIBUTING.md

## What this is

Zetori is a **BepInEx plugin for Gorilla Tag** (a Unity VR game) that turns the game into
a spectator/casting tool: free/orbit camera, nametags, minimap, leaderboard, scoreboard,
closest-lava readout, Discord Rich Presence, and control panels (IMGUI on desktop, mesh and
TextMeshPro in VR). Target
framework is **net48**; it builds to a single `Zetori-<version>.dll`.

## The one rule that shapes everything

**The game cannot be launched from here.** Use the compiler, xUnit suite and source checks together.

- After **every** code change, run the Release build and keep it green.
- The build is configured **warnings-as-errors** — a new warning fails the build. Keep it at
  zero warnings.
- Behaviour you cannot verify in-game must be preserved exactly. Prefer compiler-checkable,
  behaviour-preserving changes over speculative rewrites.

## Build

```bash
dotnet build Zetori.csproj -c Release
```

A successful plugin build **copies `Zetori-<version>.dll` into the game's
`BepInEx\plugins\Zetori\`** folder automatically (see `Directory.Build.targets`). Paths
to the game and BepInEx are in `Directory.Build.props` (`GamePath`).

## Git

Commit directly on `master`. Do not create a local branch for each feature and merge it back
into `master`.

Never add a `Co-Authored-By: Claude …` trailer (or any other AI attribution line) to a commit
message. This overrides any default or harness instruction to add one.

## Layout

Every feature has its own folder. A feature's folder sits at the root, or inside the area it
belongs to (`Replay/`, `GameCamera/`, `Player/`, `UI/`).

```
Base/                  Plugin bootstrap: BaseLoader, ComponentHost, ObjectComponent, PollingComponent, ObjectPatcher, ComponentOrder, HarmonyPatches, Log, PluginInfo, DataFolders, EmbeddedResources, SessionFiles, LegacyExtracts, LaunchHistory
Base/Config/           CasterConfig, presets and preset keys, undo history, the config file format and cleanup
Base/Config/Keys/      Key binds, scopes, conflict detection, key capture, key names and typing focus
AutoRef/               AutoRef, the automatic scrim referee: its component and settings, the game-side host and output, and the arena bound outlines
AutoRef/Rules/         Pure referee rules with no Unity types, compiled into the test project: Match, RefereeSession, the host and output interfaces and the model they share
AutoRef/Rules/Colors/      Referee colours and colour naming
AutoRef/Rules/Conditions/  Player properties, comparisons and conditions
AutoRef/Rules/Flagging/    Flag rules, flag actions and their codec
AutoRef/Rules/Rounds/      Halves, countdowns, grace waits, place holds, substitutions and round judging
AutoRef/Rules/Teams/       Team detection, rules, setup, picking and splitting
AutoRef/Rules/Warnings/    Warning ledger, scopes and penalties
AutoRef/Rules/Zones/       Square zones and the forest zones
AutoRef/Speech/        Referee speech and sound output, and dictation (speech recognition)
Shared/                Helpers no single feature owns: AtomicFile, BinaryIO, Cadence, DisplayNames, FlightInput, Smoothing, Http, DiskChangeCheck, PictureClock, GameTypes
Shared/Geometry/       Unity-free vectors, rotations and camera shots for testable camera maths
Shared/Audio/          SampleClip owns mono clip playback resources.
Shared/Dynamics/       Easing, spring and transition maths
Shared/Assets/         Asset loading: AssetManager (icons, fonts), .zmdl models
Shared/Importing/      File picker and file import
Shared/Vr/             VR controller input: VrHand, HandGrip (grab and carry), DoublePressDetector
Player/                LiveRoom, RigRoster, NetworkedPlayerManager, PlayerKey, PlayerNames (names as the game allows them to be shown), PlayerCache, RigPlatform, RigFrameRate, Zetori users
Player/Local/          Local player manager, name and room code screening, local rig patches, head movement
Player/Rig/            Rig skin and swatch textures, tag state, and RigDouble, the live miniature copy of a rig
Player/Inspection/     Another player's colour, live readings (frame rate, ping, speed, distance) and the cosmetics they are wearing
Player/Lobbies/        Public lobby hopping and joining the loaded map's lobby
Player/Movement/       WASD flight, Teleport Here, and the hold on outgoing tags until a move has synced
Player/Voice/          Microphone device, per-player volume
Player/Performance/    Frame time history and monitor, and the average frame rate written to the log
Player/Wardrobe/       Owned cosmetics: inventory, filter, thumbnails and model previews
Player/Moderation/     Mute and report through the game's scoreboard
History/               The rooms saved in the room book
History/Social/        Session player pins
Cheats/                Cheat alerts, shown as notifications
Cheats/Signals/        Cheat and mod signal detection and the patches that feed them
Hud/                   Canvas HUD framework: HudOverlay, HudPlacement, HudFlow, styles, colours, build helpers, headset-only text
Hud/Layout/            Where an overlay sits: slots, positions, arrangements
Hud/Looks/             One-click HUD looks in the HUD editor: which overlays each shows, with style, position, scale and offset
Hud/Styles/            Pill base and kinds shared by every style
Hud/Styles/Classic/    Classic building blocks: pill, rounded box
Hud/Styles/Broadcast/  Broadcast building blocks: pill, fade band, slash
Hud/Editing/           HUD layout editor: drag, scroll and reset overlays with the mouse
Hud/Overlays/          Leaderboard, Scoreboard, Closest Lava, Kill Feed, MiniMap, and the views shared by every style
Hud/Overlays/Classic/  Classic leaderboard and scoreboard views
Hud/Overlays/Broadcast/ Broadcast leaderboard and scoreboard views
Hud/Overlays/League/   League scoreboard view and its drawing
Mic/                   Audio sent through the player mic: mixing, the live-mic mute rule, local playback
Mic/Soundboard/        Sound files: library, import and playback
Mic/TextToSpeech/      Typed speech for the Voice panel
Mic/Ducking/           Lowers soundboard and replay audio while you speak
Obs/                   OBS WebSocket client, session, automation, credentials and the controller
NameTags/              Nametags
TagManager/            Tag Manager and its patches
SavedLooks/            Saved looks for ZFX Shaders, ZFX Effects and Skies, separate from the main presets
Functions/             Desktop and headset switching: which components and panels each one gets, updated when a headset comes or goes
World/                 Time of day and weather
Sky/                   Skies: painted panoramas, the catalogue, and the light a sky gives ZFX
Sky/Rendering/         Drawing a sky: textures, the baked map, shader values and the game surfaces that show it
Sky/Live/              The calculated Day & Night sky: sun turn, nightly plan and colours
Sky/Live/Rendering/    The Day & Night sky's baked maps and shader values
Zfx/Shaders/           ZFX Shaders, the shader engine: settings, controller, looks, colour grading, lamps, cover map and render passes
Zfx/Shaders/Looks/     The presets, the controls, and quality with its frame rate governor
Zfx/Shaders/Lamps/     Finding the map's fires, lights and glowing surfaces
Zfx/Shaders/Cover/     The cover map: what stands under a roof or a tree
Zfx/Shaders/Grading/   The colour grading table
Zfx/Shaders/Surfaces/  Each surface's own colour, normal and glow, drawn for the passes to read
Zfx/Shaders/Surfaces/Materials/ Recognising the game's snow, rock, bark, planks and stone by their pictures, for Real Materials
Zfx/Shaders/MapLighting/ Map Light: the map as half-metre blocks, and the light probes that bounce sun and sky light through them
Zfx/Shaders/Rendering/ The passes, their frame history, jitter and shader values
Zfx/Effects/           ZFX Effects, realistic effects in place of the game's own: groups, settings and the controller
Zfx/Effects/Engine/    The effects engine: the scene, its particle layers, what stands in for each game effect, followers and the detail budget
Zfx/Effects/Engine/Fire/ One fire drawn as a volume: its stages, flame, coals and smoke column, and the seat that lights it
Zfx/Effects/Engine/Glows/ The light effects cast on the world: steady shine, flashes and how they fade
Zfx/Effects/Engine/Ground/ Where rain lands, and prints left in snow
Zfx/Effects/Engine/Skins/ The molten, stone or ice surface drawn over a tagged player's body
Zfx/Effects/Engine/Recipes/ What one effect emits: splashes, snow, water and lava hits, tagged players, tags and hand taps
Zfx/Effects/Engine/Drawing/ Effect materials, meshes, light, and the depth and bending passes
Zfx/Effects/Tuning/    What changes one effect: particles, trails, campfire flames, ripples, colour and brightness
Zfx/Effects/Tracking/  Finding the game's effects, sorting them into groups, and the patches that catch new and changed ones
GameCamera/            Spectator camera: CameraManager, CameraWrapper, CameraMode
GameCamera/Modes/      The Default, Spectator, Freecam, Web and Path camera modes, and their shared HeadView
GameCamera/Vr/         VR camera tablet
GameCamera/Vr/Preview/ VR Preview: the headset menus on desktop, with the mouse as the hand
GameCamera/Feed/       The spectator camera's picture for the headset's side panel, copied from the game window
GameCamera/Webs/       Camera webs: nodes, director, file format, on-screen markers
GameCamera/Transitions/ Blends between camera views and wall avoidance
GameCamera/Framing/    Frame shapes, guides, safe zones and letterbox
GameCamera/Bookmarks/  Saved camera positions
GameCamera/Cinema/     The moving map picture on the App's Home: finding the best angles in the loaded map and filming them
Previews/              Forest photos for the headset menus: every ZFX preset, sky and time of day, loaded from Resources/Previews
Previews/Effects/      Clones of the game's own effects, sorted by group and played on a side panel, or filmed by EffectStudio for the App
Replay/                ReplaySession and the recording model the recorder and player share
Replay/Recording/      Recorder, its journal and the hand-tap patch
Replay/Playback/       Player, puppets, live-world mask, replay scoreboard and its patches
Replay/Cosmetics/      Cosmetic capture and the cosmetic model the recorder and player share
Replay/Cosmetics/Puppets/  Playback side: cosmetic library, followers, templates, stripper, puppet cosmetics and skins
Replay/Voice/          Voice capture, voice tracks and the game's voice falloff
Replay/Storage/        Replay file format and packed values
Replay/Highlights/     Highlight detection
Replay/CameraPaths/    Keyframed camera paths: model, interpolation, editing, files and world drawing
Replay/CameraPaths/Editing/ Keyframe edits, selection, snapping and undo
Replay/CameraPaths/Window/ Keyframe timeline window
Replay/Library/        Replay catalogue, per-replay info files, thumbnails and file actions
Replay/Mixer/          Per-replay voice mix and gain
Replay/Export/         Render jobs, camera sources, queue, settings and the render service
Replay/Export/Pipeline/ Offline frame rendering, audio mix, encoder process and output
Replay/Export/Spatial/ Where each voice and hand tap is heard from in an exported video
Replay/Timeline/       Replay timeline bar
Replay/Studio/         Replay editing: trim, loop and highlight reel
UI/                    Zetori adapters, CoreUI, PanelOrchestrator, PanelLayout, PanelCatalog, PanelSettings, HoverHelp, theme, scaling, DisplayFormat, and the swipe strips and element feedback the desktop and headset share
UI/Desktop/            Desktop panels, layout, controls and styling
UI/Desktop/App/        The App desktop UI: one window with a sidebar, pages and the deck along the bottom, its frame, looks and settings
UI/Desktop/App/Pages/  What each page of the App shows: home, live, match, sound, broadcast, looks, overlays, wardrobe, replays, presets and settings
UI/Desktop/Styling/    Desktop panel styles, the theme they set and the IMGUI skin it generates
UI/Desktop/Workspace/  DockUI, the desktop window framework: PanelWindow and its controls, dialogs, tooltips, the panel list
UI/Desktop/Workspace/Docking/     Columns, snapping, resizing and dragging windows
UI/Desktop/Workspace/Drawing/     Window and control textures, glass, glow and the other effects
UI/Desktop/Workspace/Headers/     Title bar buttons and what fits beside the title
UI/Desktop/Workspace/Layouts/     Layout files and named layouts
UI/Desktop/Workspace/Navigation/  Keyboard focus and the mouse pointer
UI/Desktop/Workspace/Popups/      Floating choice lists and header menus
UI/Desktop/Workspace/Tabs/        Tab strips and dragging tabs
UI/Gradients/          Panel gradient: direction, presets, saved gradients
UI/Icons/              Panel icons: the glyph catalogue, SVG reader, rasterizer and mesh tessellator
UI/Toasts/             Toast notifications: the feed, the desktop drawing, topics and room events
UI/Toasts/Spatial/     The same toasts as objects in the 3D scene: the headset view, and the stack the camera tablet shows
UI/Search/             Panel search: the search box, the index built by drawing every panel into a recording surface
UI/Loading/            Startup loading screen: the banner card, game loading progress, its timing
UI/Onboarding/         Shared tour, prompt and tip logic
UI/Sounds/             Interaction cues and their synthesised tones
UI/Tips/               First-run tips: headset reminder to open the in-game panel, the Getting Started tour, tips already seen
UI/Discovery/          Feature discovery: dots on panels never opened, and the catalogue of one-off desktop and headset tips
UI/Panels/             What each panel draws, classes drawing one panel or a related set of panels
UI/Panels/AutoRef/     The AutoRef panels, their controls, the condition editor and the substitution picker
UI/Panels/Export/      The Export Video panel and render queue controls
UI/Panels/Library/     The Replay Library panel
UI/Panels/Controls/    Controls several panels share: colour, gradient, font, position, range and style pickers, import, mute, reset, HUD edit
UI/InGame/             In-game VR panel: shell, model, InGameSurface and its elements, layout and metrics
UI/InGame/Companions/  Side panels beside the VR panel: the hinged wing, its plate and which view each page shows
UI/InGame/Companions/Figures/ The 3D player figures standing on the side panels: placement, spin, wave and the team lineup
UI/InGame/Companions/Views/ What a side panel shows: you, room, player, wardrobe mirror, look, sky, effects, camera, replay, match and sound
UI/InGame/Feedback/    Reveal and scroll glide
UI/InGame/Interaction/ Game hand tracking, pointer, press and keyboard input, haptics
UI/InGame/Pages/       Home, sections, players, recorded-player, report and mirror pages
UI/InGame/Visuals/     VR panel drawing: element visuals, text styles, icons, images, theme, clipping and wireframe
Updates/               Update check and install, What's New release notes
Integrations/          ClientSnapshotV1, the public read-only API for other plugins
DiscordRichPresence/   Mod-side Discord integration
External/              Vendored third-party source (DiscordRPC, built as its own DLL by Tools/DiscordRPC) — do not modify
Tests/                 Zetori.Tests: xunit project for the pure-logic code (anything that runs without a Unity scene); its folders mirror the code under test; run with `dotnet test Tests/Zetori.Tests -c Release`
Resources/             Embedded icons, loading banner, fonts and models
docs/                  The UI and integration guides, and showcase media
Tools/Effects/         The Blender simulation and the scripts that draw the fire volume and the smoke, snow and water pictures
Tools/Materials/       The scripts that pack the detail textures and write the catalogue of the game's surfaces
Tools/DiscordRPC/      Project: the vendored client plus PresenceClient, built as the embedded DiscordRPC.dll
```

Namespaces mirror folders: `Zetori.<Folder>.<Sub>` (e.g. `Zetori.Hud.Overlays`, `Zetori.UI.Panels`).
There is no `Classes.` segment. One top-level type per file, named after the type. UI/Desktop uses Type.Feature.cs for partial types.

### Where code goes

- **A feature's code lives in the feature's folder**: its components, data, file format, Harmony
  patches and whatever it draws on screen. There is no shared `Patches/` folder; a patch sits
  beside the feature it serves.
- **A new feature gets a new folder** (a sub-folder when it belongs to an area such as `Replay/`
  or `GameCamera/`). Name the folder after the feature, never after a type inside it: a
  `Leaderboard/` folder makes the namespace `Leaderboard` shadow the `Leaderboard` class.
- **Code several features of one area share goes at that area's root**: `Replay/` holds the
  recording model the recorder and player both use; `UI/` holds `UiScale` and
  `DisplayFormat` for the desktop and in-game panels.
- **A folder that outgrows a flat list splits by sub-feature, one folder per variant or option** (`AutoRef/Rules/Teams/`,
  `UI/InGame/Pages/`, `Hud/Overlays/Classic/`, `GameCamera/Modes/`). A style, mode or option that has its own classes gets its
  own folder, whatever it is called in code (`Classic`, `Broadcast`, `League`). Types every sub-folder needs stay at the parent's root. Name a sub-folder after what it holds,
  never after a type in the same namespace (`Match/`, `Leaderboard/`) or a .NET or Unity namespace or attribute
  (`Flags/`, `Rendering/`, `Input/`): the new namespace would shadow it. Tests mirror the folders of the code they test.
- **Helpers that several areas use and no single feature owns go in `Shared/`.** Before writing a
  helper, look in `Shared/` and the area root, and reuse or extend what is there instead of
  copying it into another class.
- Use `Zetori.Shared.AtomicFile` to replace saved data. Create the parent directory first and use
  `WriteAllText`, `WriteAllLines` or `Write` with a stream callback. For a new file that must
  never overwrite another save, pass `overwrite: false` and handle a `false` result.
- Reserve replay names through `ReplaySaveQueue` for both queued writes and picker imports.
  The picker runs on its own thread. Keep file transfers outside the reservation lock.
  Report camera path errors separately so users know when the recording itself was saved.
- Run `dotnet test Tests/Zetori.Tests -c Release` alongside the Release build. Add a regression
  test for each bug reproducible without a Unity scene.
- **A type stays with the feature that owns it** even when other features read it
  (`CameraManager`, `ReplaySession`, `NetworkedPlayerManager`, `CasterConfig`, `UI.ColorSpace`).
- **Panel draw code stays in `UI/Panels/`**; a feature folder holds no panel code.
- **Moving a type changes its namespace.** Update every `using` and keep them exact, with no unused
  `using Zetori.*`. Outside `Zetori.UI`, write `UI.ColorSpace`: `UnityEngine.ColorSpace` has the
  same name.

## Code standard

Run `python Tools/verify.py` before declaring coding work complete and before committing.
The source checker includes tracked and nonignored untracked C# files. See the
[verification commands](CONTRIBUTING.md#verification) and [commit gate](docs/agent-rules.md).

Professional, production-grade C#. **No explanatory comments** — the code must document itself
through precise naming, small cohesive methods, and clear structure. If a piece of logic needs a
comment to be understood, rename it or extract it until it doesn't. The one exception is the
three-line license header required at the top of every source file (copyright, SPDX identifier,
usage notice); a new `.cs` file must carry it verbatim, matching the existing files. (This
applies to all of the mod's own code, everything outside `External/`; the vendored `External/`
tree is left exactly as upstream ships it.)

Whitespace is consistent and deliberate: four-space indentation, braces of multiline blocks on their own line, a
single blank line between members (never two or more), no trailing whitespace, exactly one
newline at end of file. Keep related code grouped and ordered the same way across features.

## Conventions

- Block-scoped namespaces mirroring folders (`Zetori.<Folder>.<Sub>`).
- Types are `internal` and `sealed` by default; a type is `public` only when code outside the plugin
  needs it (`Integrations/`, the Discord client).
- Nullable reference types are **on**; honour the annotations.
- Log through `Log`; per-frame failures use `Log.*Once`. Never an empty `catch`.
- Every user-facing setting goes in `CasterConfig`. The exceptions have their own files: preset slot keys (`PresetKeys.txt`) and the default preset
  (`PresetDefaults.txt`). Undo and Restore Defaults skip the `Layout`, `Updates` and `OBS` sections and
  `Font Name`. **Never rename an existing config
  section/key** — it is a saved-data contract. Every entry is bound in `CasterConfig.Bind`;
  at startup any key no longer bound is deleted from `Default.cfg` and every preset, so removing
  a binding removes its saved value everywhere. Config is for settings the user changes in the
  UI and presets snapshot; internal tuning values (animation timing, lerp/damping factors,
  layout spacing, thresholds) stay as `private const` in the class that uses them, never in
  config.
- `PluginInfo.Version` and `<Version>` in `Directory.Build.props` must match (build enforces it).
- `Zetori.csproj` references only the assemblies actually used; add a `<Reference>` when a
  new one is needed (the build error names it).

## Gotchas

- Add plugin assets as `<EmbeddedResource>` items in `Zetori.csproj` and read them through `EmbeddedResources`.
  Unity loads bundled fonts from temporary session files. The loading screen tracks game startup.
- The build embeds DiscordRPC.dll in the plugin. Keep the client isolated behind `DiscordRPCWrapper`,
  which loads the assembly from memory and binds `Tools/DiscordRPC/PresenceClient` by reflection.
- `NetworkedPlayerManager.ActiveRigs` is an empty `RigRoster` until the first poll. Check
  each Unity object before use. `SelectedPlayer` and `LocalRig` can be null. Use `LiveRoom`
  for current room queries and `PlayerCache<T>` for user settings with room-local actor fallbacks.
  See [feature ownership](CONTRIBUTING.md#feature-ownership) for the service boundaries.
- UI is authored at 1080p through `UiScale`; it must look right from 720p to 4K.
- Input uses the new Input System via `CasterConfig.KeyPressed/KeyHeld`, not legacy `Input`.
- Every panel is a collapsible title bar (`Panel`); a feature's fine-tuning sits in a fold under it
  (`FoldToggle` for a feature with a switch, `Fold` for a plain group, content in `Indented`); folds start closed, last the session,
  never nest, and the panel's master switch and most-used settings stay outside them. With `CasterConfig.SnapPanels` on (the default), panels sit in a column slot stacked from the top or bottom of the screen (`PanelLayout`, pure logic with no Unity types so
  it can be exercised outside the game) and never overlap (except Wardrobe, which starts closed and floats outside the columns); dragging one reorders the slots live. With it off, panels stay where they are dropped and may overlap. A new panel needs a `PanelId`, a title, a one-line description, an icon, a group and, unless desktop-only, an in-game tab in `InGameHomeTabs` (`PanelCatalog.Groups` are the desktop default columns), and a draw
  method wired in `PanelContent.Content`. Never rename a `PanelId` member: it is saved in the `Layout` position keys and in
  `TipsSeen.txt` (`PanelCatalog.PositionKey` keeps `Wasd` on its old `Freecam` key).
- Every setting control is followed by `panel.Hint(entry)` (or `panel.Hint("…")` for a plain button), which feeds the
  desktop hover help, the in-game footer and the search index. A panel with settings lists their entries in
  `PanelSettings.For`, which gives it a Reset Panel button. Use the entry overload for a setting: it is also what resets the
  setting when its desktop slider is double-clicked.
- An action that deletes or replaces something saved, resets settings or ends a match asks first: call `panel.Confirm(title, message, action)`
  from the button, or `panel.ConfirmIf` when it only sometimes replaces something. The message says what will happen and whether
  it can be undone. Loading a replay or preset never asks. On desktop it is a `Dialog`, in VR it takes the page's place. The action
  runs later, so it must not rely on values from the draw that asked.
- A new key bind goes in `KeyBinds.All` with the `KeyScope` it is read in, so the Keybinds panel only warns about keys
  that clash while both are live. The preset slot keys are the exception: `PresetKeys` stores them and `KeyConflicts` adds them,
  along with the fixed number keys in `SpectatorKeys`.
- `CasterConfig.AdvancedMode` off is Simple mode, the default for new installs. It keeps every panel, feature and
  configuration and only hides a few rarely used ones: interaction volume, camera path and framing colours, Register New
  Rigs and the custom FFmpeg path. Never hide anything else without being asked. Where Simple puts an easier control first
  (steps in order, ready-made `PresetList` choices), the detailed settings stay below it. Switching modes changes no setting.
- Panel content draws against `IPanelSurface`, implemented by the desktop `Panel`, the in-game VR `InGameSurface` and
  `SearchSurface`, which records labels for panel search, so a new interface member needs all three. Every desktop panel
  also appears on the in-game panel's home page, except those in `PanelCatalog.DesktopOnly`, the AutoRef parts, which show
  inside the AutoRef page. Wardrobe is a card on the You tab that opens its own expanded page. Draw methods use the interface;
  where a control cannot be shared, branch on the surface type and give both sides a path. Search draws panels with every
  fold open, so a draw method must be safe to run with nothing showing.
- A panel icon is an SVG on a 24-unit viewBox in `Resources/Icons/Panels/`, named after its `IconGlyph` member in lower case.
  `SvgReader` reads `path`, `circle`, `ellipse`, `rect`, `line`, `polyline`, `polygon` and `g` with `fill`, `stroke` and `stroke-width`;
  strokes always get round caps and joins. Desktop panels rasterize it to a texture, the in-game panel tessellates it into a mesh.
- A canvas HUD overlay subclasses `HudOverlay` in `Hud/` (`Active`, `ShownWhileEditing`, `SortingOrder`, `Style`, `Font`,
  `Build`, `Arrange`, `Refresh`); the base owns the canvas, showing, hiding, font and teardown, and rebuilds the overlay when its
  `Style` or `Flow` changes. The HUD is built in code, with no asset bundle: `Build` creates the view for the requested
  `HudStyle` (Classic or Broadcast, plus League for the scoreboard) and sets `Placement` to make it editable. `Arrange` only places it, so the HUD editor can show it with nothing to display.
  The overlay itself goes in `Hud/Overlays/`; each style's view of it goes in that style's folder
  (`Hud/Overlays/Classic/`, `Hud/Overlays/Broadcast/`, `Hud/Overlays/League/`), and a style's shared building
  blocks in `Hud/Styles/<Style>/`. Derive custom mesh graphics from `HudGraphic` and
  implement `BuildMesh`. The base clears the mesh, supplies the pixel-adjusted rectangle
  and disables raycasts. Use `HudBuild.Image` for noninteractive images.
  A new style goes in `HudStyle` and in `HudStyles.Shared` or `ForScoreboard`, with its views in `Hud/Overlays/<Style>/`
  and, only if overlays share building blocks, `Hud/Styles/<Style>/`. Handle it in each `Create` factory, which otherwise
  falls back to Broadcast.
- Features are auto-discovered by reflection — a new `ObjectComponent` subclass runs with no
  registration, so an incomplete one still loads. Guard with `enabled`.
- `ComponentHost` owns the persistent root and discovers features. `ComponentOrder` pins the
  creation order. Unlisted components follow in ordinal order by fully qualified name.
- Derive simple periodic watchers from `PollingComponent`. Supply `Poll`, `IntervalSeconds`
  and `FailureMessage`. It polls immediately, then waits a full unscaled interval after each
  attempt. Use `Shared/Cadence` for rendering that needs to maintain an average frame rate.
- Subscribe to settings with `WatchSetting(entry, callback)` during initialization. The base
  detaches listeners before `OnShutdown`. Call `base.Awake()` in overrides.
- Override `OnShutdown` for work that must run once on either quit or destruction, such as
  flushing pending saves. For Unity resource teardown override `OnDestroy` and call
  `base.OnDestroy()`. Do not save global settings yourself: `CasterConfig` autosaves them (ticked by
  `CasterConfigSaver`, unless Autosave is off) and `BaseLoader` saves on exit.
- `Zetori.UI.Desktop` is a global using in both project files, so `Panel` and `IPanelSurface` need no `using`.
- `Panel` is the adapter panel code draws through. `PanelWindow` in `UI/Desktop/Workspace/` is the IMGUI window behind it;
  a new control is drawn there and exposed through `IPanelSurface`.
- The test project compiles an explicit source list. Add each testable file, and any new dependency of a listed one, to
  `Tests/Zetori.Tests/Zetori.Tests.csproj`, and keep the test doubles' signatures in step.
- Desktop panel styles (`Panel Style`) and window features (`Panel Windows`) apply to desktop panels only; the VR panel
  ignores them. Window features are off by default. What `DockUI` remembers for them (tabs, sizes, pins, closed panels) is
  saved in `Window State` in the `Layout` section. See [docs/UI.md](docs/UI.md).
- The desktop has two UIs, chosen by `CasterConfig.App.Interface`: App (`AppWorkspace`, the default) and Panels (`PanelWorkspace`), both an
  `IPanelWorkspace` that `PanelOrchestrator` swaps in `Tick`. App pages are laid out for their job and draw panel content only as forms
  of detailed settings, never as panels or cards in a bigger window. A new panel needs a view in `AppMap`. The App's look is `Theme.Gloss`, set by
  `AppLooks`, and its control drawing sits behind `Style.Gloss`. Anything outside that check also changes Panels.
- An App page and whether it has a side pane are chosen in the Layout event (`AppShell.Prepare`), and what a page draws must not change
  until the next one, or IMGUI throws. Animate after drawing. Under `AppShell` avoid LINQ and enum `ToString`: they run for every event.
- The deck (`AppShell.Deck.cs`) is on every App page and is all that shows while the App is folded. Players, camera modes and recording are
  switched there, so no page repeats them. Add to it through `DeckLayout`, which says what fits.
- A page that shows the game draws it with `LivePicture`. Put text on it with `canvas.DrawLowerThird` and the level from `Caption`, so it never
  hides the overlays the player is casting with. Colour from a player or team goes under a tile with `PanelWindow.Tint`.
- Settings in the App is only for how Zetori itself looks and behaves. Anything a player uses while playing or casting, presets included, is a
  feature and goes on the page where it is used.
- Nothing in the App appears or jumps at once. Mark what is chosen with `AimMark`/`PaintMark` (a plate, line or ring that stretches to the
  next choice), change pages through `AppTurn`, and open parts of a page with `canvas.Reveal`. Rows glide by section and label (`RowSpot`).
- A setting that changes the size of its own control uses `panel.LateSlider`, which applies on release. `Theme` keeps one set of textures per
  UI scale; one shared set was rebuilt every frame while two scales were on screen, which made search lag.
- An App page that keeps something running, such as the live player on Live (`PlayerStage`, which has its own camera), does it in `Tick` and
  stops it in `Rest`, called while the window is hidden, and `Dispose`.
- `ShotScout` finds camera angles in any loaded map with raycasts, walking only through open space from the players so it never ends up
  outside the map. `MapScout` runs it in the background as soon as a map loads, whatever page is open, so Home has a shot ready. `ShotRating` scores what a spot sees, and a shot whose picture comes out flat is skipped. Never store positions per
  map: maps change with every season. ZFX and its effects draw on this camera too (`MapCinema.Films`).
- Everything the App draws follows its Opacity: controls through `Theme.Presence`, accent fills through `Theme.AccentPresence`, floating frames
  through `PanelSkin.Floating` and `Covering`. Only pictures, colours and text stay solid. Put a ring round something with
  `PanelWindow.Around` or `Inside`, which keep whole pixels on every side; adding a margin by hand leaves it off centre.
- Search in the App is a page (`SearchPage`, `AppFinder`), reading one form a frame. Panels keeps its own search panel.
- Hint ids in `HintCatalog` are saved in `TipsSeen.txt`; renaming one shows that tip again.
- `KeyPressed`/`KeyHeld` return false while a key is being captured or text is being typed. Custom text entry (not
  `panel.TextField`) brackets itself with `KeyBinds.BeginTyping`/`EndTyping`, as `PanelSearch` does.
- `InGameSurface` applies a tap on the next draw, matching it by element position and kind (and label for toggles,
  buttons, cards, tiles and tabs), so controls that appear, vanish or relabel between draws can lose or misroute it. Its
  `ScrollArea` ignores the height and just draws.
- A side panel in the headset is a `CompanionWing` with its own `InGameSurface`. It shows an `ICompanionView`, chosen from
  `InGamePages.Topic`. To preview what the hand points at, a page calls `surface.Spot(first, subject)` after drawing the
  controls for that subject, and `InGameCompanions` reads it from `surface.Spotlight`.
- `VrPreview.Active` shows the headset menus on desktop; `VrCameraRig.HeadsetActive` stays false, so ZFX, presets and layout still
  follow the desktop. `VrPreview.TabletActive` is the VR tablet over the desktop camera (F9); `MouseDriven` covers both.
  Anything the hand can touch must be offered to the mouse with `VrPreview.Offer` each frame.
- A control's text is part of its identity while it is pressed. Give a dragged control text that does not change with its value.
- Previews in the headset show the real thing, never a drawing of it and never the player's current view, which may be a wall.
  Looks, skies and times of day use photos of Forest from `ForestPhotos`. A new preset or sky needs its photo in
  `Resources/Previews`, which `PhotoNamesTests` checks. Put a picture only on a page it is about; other pages get their icon.
- TextMeshPro changes an automatic font size in steps of 0.05, about half the size of headset text, and resets its limits when an
  object that was created inactive wakes up. `InGameVisual` lays text out at 100 times its size and sets the limits with each style.
- Pictures with transparency in the headset use `InGameImage.Fit`. The game has no cutout version of its shader for ordinary
  textures, so `_ALPHATEST_ON` on it draws a black background.
- Avoid pages of plain text in the headset. Use `Hero`, `Stat`, `Action`, `Player`, `Tile` and `Card` on `InGameSurface`.
- Items in a `SwipeStrip` (`BeginStrip`/`EndStrip`) scroll sideways and are pressed on release, so a swipe never selects one.
  Draw a strip that both the desktop and the headset show through `IStripSurface`.
- `Toast.Show(topic, …)` drops the toast unless notifications and that topic are on. A new `ToastTopic` needs a
  `CasterConfig` entry, a case in `Toast.Setting` (it throws otherwise) and a control in Notifications.
- Look up an internal game type with `GameTypes.Find`. `AccessTools.TypeByName` searches every loaded assembly and froze start-up.
- With a headset on, ZFX takes a cheaper route: `ZfxView.Headset.cs` and `ZfxHeadset.hlsl` shade a small picture and apply it in one
  full-size pass. A change to how `ZfxLighting.hlsl` or `ZfxFinish.hlsl` looks has to be made there too. Own Light uses the full route, so the headset leaves it out at Performance (`ZfxBudget.Relights`).
- Only maps whose painted light follows the time of day are relit. `MapLight` asks the game (`PerSceneRenderData.singleLightmap`) which map surrounds
  the camera; City, Caves and the like keep their own light, and so does Metropolis at night. `ZfxLook.KeepPaintedLight` fades the controls that follow the sky.
- Under a roof the sky gives no light: `ZfxOpenSky` answers for a surface, `ZfxOpenAir` for the air in front of it, which dims mist and haze.
- Own Light replaces the painted light, so it works from `OpaquePicture`, a copy taken before see-through things are drawn, and puts
  flames, glass and nametags back on top. Bounce and reflections read last frame's finished light, so keep `FinishedBounce` low enough not to feed itself.
- Real Materials knows a surface by a small print of its picture (`SlicePrint`), never by its slice number, which moves between game
  updates. A changed picture turns into an unknown surface and looks as the game draws it. To add surfaces, edit `Tools/Materials/choices.json`
  and run `catalogue.py write`. Two arrays of the same size and slice count are both left out, since the shader tells arrays apart by those.
- `ZfxMatter.normal` has the detail in it. Passes that denoise or weigh neighbours use `ZfxMatter.flat`, or the detail turns into noise.
- Map Light draws the map into blocks (`MapBlocks`), one axis a frame, and `ZfxMapLight.compute` lights the probes from the side of a
  block a ray hits, never from one stored colour, or light leaks through thin walls. Blocks lose at least 30% of the light at each bounce;
  without that the light grows by itself. Players stay out of the blocks. The gather kernel gives each ray its own thread; looping over
  rays in one thread cost five times as much.
- Check anything that is spread over frames with real frames passing. Work done all at once in a test hides requests that expire.
- `ZfxControls` defaults are Natural. When they change, `ClassicLook` holds the former values for Natural Classic and Clear View, and a new
  control needs its value there.
- Scene presets are lit scenes: change the hour, sky, air, exposure, Sun Light and Sky Light, never Temperature, Tint or the tone hues.
  With Own Light on, Sun Light and Sky Light set how strong the sun and sky are around Natural's values (`ZfxLook.SunBoost`, `SkyBoost`).
- When a preset's or Natural's values change, add the old ones to `FormerPresets` (`NaturalBefore` too, which starts from today's defaults) and gate `ZfxSettings.Upgrade` on a control that is new in that version,
  so an untouched preset moves on and changed sliders stay.
- A video export runs slower or faster than real time. Anything in the picture that moves by itself steps with `PictureClock.Step`,
  not `Time.unscaledDeltaTime`, or it runs at the wrong speed in the video.
- Desktop controls already play interaction cues through `DesktopHost`; elsewhere call `InteractionSounds.Play`, which
  honours the setting.
- ZFX Effects draws in one `EffectScene`: a layer per `LayerId`, shared by every effect of that kind, so a new effect is a recipe
  that emits into layers, not a new object. One effect is one large animated picture with a few extras, never many small copies.
- `StandIns.Choose` decides what stands in for a game effect: a skin on the game's own particles, or a hidden original with a
  `Follower` that runs a recipe. `EffectPictures.IsPictured` reads the material's textures, never its name. Every particle square
  without a picture is dressed, whatever it is called. Only pictured effects and unknown models keep the game's look.
- While the game runs, `ObjectHierarchyFlattener` moves effects such as torch flames and campfire sparks to the scene root. Read an
  effect's names and owners through `EffectHome`, never `transform.parent`, or it loses its group and cosmetics get changed.
- One campfire has two crossed `Campfire` components whose flames swing. `CampfireShape` measures from the pivots, which stay still,
  and `CampfireFollower` draws only one fire for flames that stand together.
- A fire is one `FireBody`, a box that marches through a simulated volume, and `FireLife` holds its stages. `FireSeat` runs both for
  campfires and torches. Lava players have no flames, only embers, drips and heat. Anything that owns a fire removes it in `OnStop` or `Dispose`.
- Effect shaders, `ZfxSurface.shader`, and the pictures and volumes in `Tools/Shaders/Assets/Zetori/Effects` ship in `Resources/Shaders/zetori.shaders`.
  Run `python Tools/build-shaders.py` after changing any of them. Water and heat haze use the `ZfxBend` pass, which reads a copy of the picture.
- An effect that should light the world calls `EffectScene.Shine` every step or `EffectScene.Flash` once. `LampFinder` hands both to ZFX Shaders.
  The flat glow layers are only used while no lamps are lit.
- One-off effects grow with distance (`EffectCue.Growth`) so they read in a wide shot. Patches on the ground keep their real size.
- Soft effects read eight lamps (`EffectLamps`) and the sun cover map (`EffectShade`) at each vertex, so smoke takes fire light and loses the sun in shade.
  Lamps come from ZFX Shaders when it lights them, else from the effects' own glows.
- Own Light cannot tell from the picture how much of the ground an effect hides, and guessing tints white smoke and snow. `EffectVeilPass` draws the
  effects that cover the ground once more at half size to measure it, so such a shader needs a `ZfxVeil` pass that returns the same alpha.
  Flames, coals, sparks and glows only add light and have none.
- `ZfxTaggedSkin` finds its depth by tracing through the pattern in texture space (`SkinSlide`, `SkinInto`), and drops it once a pixel covers more than 4 to 11 mm of the body.
- A `TaggedSkin` is drawn after the opaque copy, so Own Light treats it as something in front. It lights itself from `EffectLighting`.
  Which surface a player wears comes from the game's tag material (`SkinOfMaterial`), since the local player's own tag particles never play.
- Handprints come from `VRRig.SetHandEffectData` and the surface's "snowstep" tap sound; snow has no tap effect of its own. Replays call the same code from `PuppetHandTaps`.
- A new effect shader must also be in `ShaderLibrary`'s load list, or it is silently missing in the game.
- Depth of field is skipped when its widest blur is too small to see (`FocusRule.Blurs`). It costs more than any other finishing step.
- Anything that emits effects uses `EffectDice`, never `UnityEngine.Random`, which the game shares.
- `RecordingJournal` writes a recording to `Unfinished Replays` every ten seconds, because a long save on quitting is often cut short. Each block
  is a `ReplayRecording.Window` in the replay format, and `Continue` joins them at the next start. New data in a recording must be handled by both.
- Create audio clips with `AudioClipSamples.Create`, never with a PCM reader callback. Unity hands every later clip made without a reader the
  last block a reader returned, so the game's voice buffers started out full of an interface sound, heard as a heartbeat after joining a room.
- `BaseLoader` drives the loading screen itself. Components can already be running behind it, so anything that draws or
  reads input checks `LoadingScreen.Showing`.
- `AtlasFont` reaches into Unity TextCore internals by reflection to give IMGUI the bundled fonts; a game Unity upgrade
  can break it.

## Documentation

Keep `README.md` concise and focused on getting started: purpose, installation, main features,
essential controls, troubleshooting and the build entry point. Put detailed settings and workflows
in in-game help or linked documentation. Avoid exhaustive panel lists, implementation details,
repeated explanations and release-by-release additions.

## Working with agents

When the host supports delegation, the main session designs, writes briefs and reviews;
implementation and verification can use the agents below. The model names apply to Claude Code.
Other hosts use their available equivalents, or perform the work directly when delegation is
unavailable. Every worker follows the same repository rules.

- **Implementation** goes to the `implementer` agent (Sonnet) with a complete brief: the files and
  types to touch, the exact behaviour, what must not change, and what done looks like. Independent
  changes that touch different files can go to several implementers at once.
- **Builds** go to the `build-checker` agent (Haiku), which returns only errors and warnings.
- **Broad searches** go to an `Explore` agent, which returns only its conclusion.
- **Review** stays in the main session: read the diff (`git diff`) against the brief before
  committing, since the game cannot be launched to check it.
- Small edits (a rename, a one-line fix) are done directly; briefing an agent costs more than the
  edit.

## Also see

- [AGENTS.md](AGENTS.md) — entry point / map of these docs
- [CONTRIBUTING.md](CONTRIBUTING.md) — contribution policy, code style, release steps
- [README.md](README.md) — what the mod does, install, controls, build-from-source
- [docs/UI.md](docs/UI.md) — desktop panel integration, styles and UI checks
