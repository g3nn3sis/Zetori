# Working in Zetori

Instructions for an AI agent (or any new contributor) working in this repository. Read this
before changing code.

## What this is

Zetori is a **BepInEx plugin for Gorilla Tag** (a Unity VR game) that turns the game into
a spectator/casting tool: free/orbit camera, nametags, minimap, leaderboard, scoreboard,
closest-lava readout, Discord Rich Presence, and an in-game IMGUI control panel. Target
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
Base/                  Plugin bootstrap: BaseLoader, ComponentHost, ObjectComponent, ObjectPatcher, ComponentOrder, HarmonyPatches, Log, PluginInfo, DataFolders, EmbeddedResources, LaunchHistory
Base/Config/           CasterConfig, presets and preset keys, undo history, the config file format and cleanup
Base/Config/Keys/      Key binds, key scopes and conflict detection
Base/Remote/           Assets and assemblies downloaded from R2 at launch: manifest, hash-checked download, session temp files, remote assembly loading
AutoRef/               AutoRef, the automatic scrim referee: its component, settings and panel state
AutoRef/Rules/         Pure referee rules with no Unity types, compiled into the test project: Match, RefereeSession, the host and output interfaces and the model they share
AutoRef/Rules/Colors/      Referee colours and colour naming
AutoRef/Rules/Conditions/  Player properties, comparisons and conditions
AutoRef/Rules/Flagging/    Flag rules, flag actions and their codec
AutoRef/Rules/Rounds/      Halves, countdowns, grace waits, place holds, substitutions and round judging
AutoRef/Rules/Teams/       Team detection, rules, setup, picking and splitting
AutoRef/Rules/Warnings/    Warning ledger, scopes and penalties
AutoRef/Rules/Zones/       Square zones and the forest zones
AutoRef/Speech/        Referee announcements: speech and sound output
Shared/                Helpers no single feature owns: AtomicFile, BinaryIO, DisplayNames, Smoothing, Http, DiskChangeCheck
Shared/Audio/          SampleClip owns mono clip playback resources. SampleReader handles PCM reads and seeks.
Shared/Assets/         Asset loading: AssetManager (icons, fonts), .zmdl models
Shared/Dynamics/       Motion maths with no Unity types: Easing curves and the Spring
Shared/Importing/      File picker and file import
Shared/Vr/             VR controller input: VrHand, HandGrip (grab and carry), DoublePressDetector
Player/                LiveRoom, RigRoster, NetworkedPlayerManager, PlayerKey, PlayerCache, RigPlatform, RigFrameRate, Zetori users
Player/Local/          Local player manager, local rig patches, head movement
Player/Rig/            Rig skin and swatch textures, tag state
Player/Movement/       WASD flight, Teleport Here
Player/Exaggeration/   Rig Exaggeration and its patch
Player/Voice/          Microphone device, per-player volume
Player/Moderation/     Mute and report through the game's scoreboard
History/               Players met, saved rooms, session stats
Cheats/                Cheat alerts, shown as notifications
Cheats/Signals/        Cheat and mod signal detection and the patches that feed them
Hud/                   Canvas HUD framework: HudOverlay, HudPlacement, HudFlow, styles, colours, build helpers, headset-only text
Hud/Layout/            Where an overlay sits: slots, positions, arrangements
Hud/Looks/             One-click Broadcast looks: the styles, fonts and colours each one applies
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
NameTags/              Nametags
TagManager/            Tag Manager and its patches
FunFeatures/           Fun Features: poses on your own rig that the room sees, and the patch that applies them
World/                 Time of day and weather
GameCamera/            Spectator camera: CameraManager, CameraWrapper, CameraMode
GameCamera/Modes/      One class per camera mode
GameCamera/Photo/      Photos: capture, cutout and chroma-key backgrounds, player isolation, thirds grid
GameCamera/Vr/         VR camera tablet
GameCamera/Webs/       Camera webs: nodes, director, file format, on-screen markers
Replay/                ReplaySession and the recording model the recorder and player share
Replay/Recording/      Recorder and the hand-tap patch
Replay/Playback/       Player, puppets, live-world mask, replay scoreboard and its patches
Replay/Cosmetics/      Cosmetic capture and the cosmetic model the recorder and player share
Replay/Cosmetics/Puppets/  Playback side: cosmetic library, followers, templates, stripper, puppet cosmetics and skins
Replay/Voice/          Voice capture and voice tracks
Replay/Storage/        Replay file format and packed values
Replay/Highlights/     Highlight detection
Replay/CameraPaths/    Keyframed camera paths
Replay/Timeline/       Replay timeline bar
UI/                    IMGUI panel system: CoreUI, PanelOrchestrator, PanelLayout, PanelCatalog, PanelSettings, Panel, HoverHelp, theme, scaling, DisplayFormat
UI/Gradients/          Panel gradient: direction, presets, saved gradients
UI/Icons/              Panel icons: SVG reader, rasterizer (desktop textures), tessellator (in-game meshes)
UI/Toasts/             Toast notifications: the feed, the desktop drawing, topics and room events
UI/Toasts/Spatial/     The same toasts as objects in the 3D scene: the headset view, and the stack the camera tablet shows
UI/Search/             Panel search: the search box, the index built by drawing every panel into a recording surface
UI/Loading/            Startup loading screen: the banner card, download and game loading progress, its timing
UI/Tips/               First-run tips: headset reminder to open the in-game panel, the Getting Started tour, tips already seen
UI/Discovery/          Feature discovery: dots on panels never opened, one-off contextual tip cards and their schedule
UI/Panels/             What each panel draws, classes drawing one panel or a related set of panels
UI/Panels/AutoRef/     The AutoRef panels, their controls, the condition editor and the substitution picker
UI/Panels/Controls/    Controls several panels share: colour, gradient, font, position, range and style pickers, import, mute, reset, HUD edit
UI/InGame/             In-game VR panel: world-space surface, layout, model
UI/InGame/Feedback/    Per-element hover, press, reveal and scroll-glide state for the in-game panel
UI/InGame/Interaction/ Finger pointer, hands, press, keyboard
UI/InGame/Pages/       Player, players, recorded-player and report pages
UI/InGame/Visuals/     Drawing of icons, images, clips, text styles and the wireframe
Updates/               Update check and install, What's New release notes
DiscordRichPresence/   Mod-side Discord integration
External/              Vendored third-party source (DiscordRPC, built as its own DLL by Tools/DiscordRPC) — do not modify
Tests/                 Zetori.Tests: xunit project for the pure-logic code (anything that runs without a Unity scene); its folders mirror the code under test; run with `dotnet test Tests/Zetori.Tests -c Release`
Resources/             Assets: panel icons (SVG in Icons/Panels/, embedded); icons, fonts and models are hosted on R2
Tools/                 DiscordRPC/ project: the vendored client plus PresenceClient, built as the downloaded DiscordRPC.dll
```

Namespaces mirror folders: `Zetori.<Folder>.<Sub>` (e.g. `Zetori.Hud.Overlays`, `Zetori.UI.Panels`).
There is no `Classes.` segment. One top-level type per file, named after the type.

### Where code goes

- **A feature's code lives in the feature's folder**: its components, data, file format, Harmony
  patches and whatever it draws on screen. There is no shared `Patches/` folder; a patch sits
  beside the feature it serves.
- **A new feature gets a new folder** (a sub-folder when it belongs to an area such as `Replay/`
  or `GameCamera/`). Name the folder after the feature, never after a type inside it: a
  `Leaderboard/` folder makes the namespace `Leaderboard` shadow the `Leaderboard` class.
- **Code several features of one area share goes at that area's root**: `Replay/` holds the
  recording model the recorder and player both use; `UI/` holds `UiScale`, `Textures` and
  `DisplayFormat` for the desktop and in-game panels.
- **A folder that outgrows a flat list splits by sub-feature, one folder per variant or option** (`AutoRef/Rules/Teams/`,
  `UI/InGame/Pages/`, `Hud/Overlays/Classic/`, `GameCamera/Modes/`). A style, mode or option that has its own classes gets its
  own folder, whatever it is called in code (`Classic`, `Broadcast`, `League`). Types every sub-folder needs stay at the parent's root. Name a sub-folder after what it holds,
  never after a type in the same namespace (`Match/`, `Leaderboard/`) or a .NET or Unity namespace or attribute
  (`Flags/`, `Rendering/`, `Input/`): the new namespace would shadow it. Tests mirror the folders of the code they test.
- **Helpers that several areas use and no single feature owns go in `Shared/`.** Before writing a
  helper, look in `Shared/` and the area root, and reuse or extend what is there instead of
  copying it into another class.
- Use `Shared/AtomicFile` to replace saved data. Create the parent directory first and use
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

Run the [verification commands](CONTRIBUTING.md#verification) before committing. The source
checker reads tracked files, so stage new files before the final check.

Professional, production-grade C#. **No explanatory comments** — the code must document itself
through precise naming, small cohesive methods, and clear structure. If a piece of logic needs a
comment to be understood, rename it or extract it until it doesn't. The one exception is the
three-line license header required at the top of every source file (copyright, SPDX identifier,
usage notice); a new `.cs` file must carry it verbatim, matching the existing files. (This
applies to all of the mod's own code, everything outside `External/`; the vendored `External/`
tree is left exactly as upstream ships it.)

Whitespace is consistent and deliberate: four-space indentation, braces on their own line, a
single blank line between members (never two or more), no trailing whitespace, exactly one
newline at end of file. Keep related code grouped and ordered the same way across features.

## Conventions

- Block-scoped namespaces mirroring folders (`Zetori.<Folder>.<Sub>`).
- `internal` and `sealed` by default; `public` only when required.
- Nullable reference types are **on**; honour the annotations.
- Log through `Log`; per-frame failures use `Log.*Once`. Never an empty `catch`.
- Every user-facing setting goes in `CasterConfig`. **Never rename an existing config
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

- Assets other than the panel SVGs and the loading screen's banner are not embedded. A new one is a `<RemoteAsset>` item in `Zetori.csproj`
  and is read with `RemoteAssets.Read`. Every remote asset downloads at launch. The build
  pins its SHA-256 in the DLL and uploads it to R2 with `wrangler` whenever its hash is new (markers in
  `obj/remote-uploaded/`, shared by Debug and Release; delete them to force a re-upload, `-p:UploadRemoteAssets=false` to skip). Zetori's components and Harmony patches start only once the downloads settle. `LoadingScreen` (`UI/Loading/`),
  drawn by `BaseLoader`, shows their progress and then the game's own loading; it can only use config and the UI framework, since no component may exist yet.
- `Zetori.csproj` does not reference DiscordRPC, so no Zetori type can name a DiscordRPC type (a field, base type or
  signature naming one makes that type fail to load while the download is pending, which also breaks any mod or game
  code that scans all types). Zetori calls it only through `Tools/DiscordRPC/PresenceClient`, bound by reflection in
  `DiscordRPCWrapper` with plain .NET types; extend Rich Presence there.
- `NetworkedPlayerManager.ActiveRigs` is an empty `RigRoster` until the first poll. Check
  each Unity object before use. `SelectedPlayer` and `LocalRig` can be null. Use `LiveRoom`
  for current room queries and `PlayerCache<T>` for user settings with room-local actor fallbacks.
  See [feature ownership](CONTRIBUTING.md#feature-ownership) for the service boundaries.
- UI is authored at 1080p through `UiScale`; it must look right from 720p to 4K.
- Input uses the new Input System via `CasterConfig.KeyPressed/KeyHeld`, not legacy `Input`.
- Every panel is a collapsible title bar (`Panel`); a feature's fine-tuning sits in a fold under it
  (`FoldToggle` for a feature with a switch, `Fold` for a plain group, content in `Indented`); folds start closed, last the session,
  never nest, and the panel's master switch and most-used settings stay outside them. With `CasterConfig.SnapPanels` on (the default), panels sit in a column slot stacked from the top or bottom of the screen (`PanelLayout`, pure logic with no Unity types so
  it can be exercised outside the game) and never overlap; dragging one reorders the slots live. With it off, panels stay where they are dropped and may overlap. A new panel needs a `PanelId`, a title, a one-line description, an icon, a group and, unless desktop-only, an in-game tab in `PanelCatalog` (`Groups` are the desktop default columns, `InGameTabs` the in-game home tabs), and a draw
  method wired in `PanelContent.For`. Never rename a `PanelId` member — it is the saved `Layout` key.
- Every setting control is followed by `panel.Hint(entry)` (or `panel.Hint("…")` for a plain button), which feeds the
  desktop hover help, the in-game footer and the search index. A panel with settings lists their entries in
  `PanelSettings.For`, which gives it a Reset Panel button.
- A new key bind goes in `KeyBinds.All` with the `KeyScope` it is read in, so the Keybinds panel only warns about keys
  that clash while both are live.
- Panel content draws against `IPanelSurface`, implemented by the desktop `Panel` and the in-game VR
  `InGameSurface`, so every desktop panel also appears on the in-game panel's home page, except those in `PanelCatalog.DesktopOnly` and the AutoRef parts, which show inside the AutoRef page. Draw methods
  must only use the interface; anything desktop-specific breaks the in-game panel.
- A panel icon is an SVG on a 24-unit viewBox in `Resources/Icons/Panels/`, named after its `IconGlyph` member in lower case.
  `SvgReader` reads `path`, `circle`, `ellipse`, `rect`, `line`, `polyline`, `polygon` and `g` with `fill`, `stroke` and `stroke-width`;
  strokes always get round caps and joins. Desktop panels rasterize it to a texture, the in-game panel tessellates it into a mesh.
- A canvas HUD overlay subclasses `HudOverlay` in `Hud/` (`Active`, `ShownWhileEditing`, `SortingOrder`, `Style`, `Build`,
  `Arrange`, `Refresh`); the base owns the canvas, showing, hiding, font and teardown, and rebuilds the overlay when its
  `Style` or `Flow` changes. The HUD is built in code, with no asset bundle: `Build` creates the Classic or Broadcast view
  and sets `Placement` to make it editable. `Arrange` only places it, so the HUD editor can show it with nothing to display.
  The overlay itself goes in `Hud/Overlays/`; each style's view of it goes in that style's folder
  (`Hud/Overlays/Classic/`, `Hud/Overlays/Broadcast/`, `Hud/Overlays/League/`), and a style's shared building
  blocks in `Hud/Styles/<Style>/`. Derive custom mesh graphics from `HudGraphic` and
  implement `BuildMesh`. The base clears the mesh, supplies the pixel-adjusted rectangle
  and disables raycasts. Use `HudBuild.Image` for noninteractive images.
  Give each new style a folder under both overlays and styles.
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
  `base.OnDestroy()`. Keep the loader responsible for saving global settings.

## Documentation

Keep `README.md` concise and focused on getting started: purpose, installation, main features,
essential controls, troubleshooting and the build entry point. Put detailed settings and workflows
in in-game help or linked documentation. Avoid exhaustive panel lists, implementation details,
repeated explanations and release-by-release additions.

## Working with agents

The main session (Opus) designs, writes briefs and reviews; it does not do bulk coding itself.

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
