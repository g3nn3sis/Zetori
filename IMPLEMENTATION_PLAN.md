# Creator Update implementation plan

Spec: [CREATOR_UPDATE.md](CREATOR_UPDATE.md). Progress: [TODO.md](TODO.md). Repository rules:
[CLAUDE.md](CLAUDE.md). The rules in CLAUDE.md win where they differ from this file.

## Existing architecture

| Area | Owner | What matters here |
| --- | --- | --- |
| Components | `Base/ComponentHost`, `ObjectComponent`, `ComponentOrder` | Features are discovered by reflection; `OnShutdown` runs once on quit |
| Camera | `GameCamera/CameraManager`, `CameraWrapper`, `Modes/` | One window camera (the game's shoulder camera). `LateUpdate` picks a mode and the mode writes the transform directly. The VR tablet camera is separate (`Vr/VrCameraRig`) |
| Replay | `Replay/ReplaySession`, `Playback/ReplayPlayer`, `Recording/ReplayRecorder` | `player.Tick(unscaledDeltaTime)` poses puppets at 20 Hz samples; `Seek` works at any time |
| Files | `Replay/Storage/ReplayFile` (`.gcreplay`, GZip, version 11), `CameraPaths/CameraPathFile` (`.gcpath`) | No map, thumbnail or metadata block. `Shared/AtomicFile` replaces saved files |
| Audio | `Mic/MicOutput`, `MicMix`, `MicMixProcessor`; `Replay/Voice/TrackPlayer` | Soundboard and speech are mixed into the Photon voice frame; replay voices are `AudioSource`s |
| Look | `Zfx/Shaders/ZfxController` | Renders only for the window camera and the headset |
| HUD | `Hud/HudOverlay`, `HudCanvas` | Screen-space overlay canvases: invisible to a camera that renders into a texture |
| UI | `UI/Desktop/IPanelSurface`, `PanelCatalog`, `PanelContent`, `InGameHomeTabs` | One draw method serves desktop, headset and search |

Reuse: `Shared/Dynamics/Easing` and `Spring`, `Shared/AtomicFile`, `Shared/BinaryIO`,
`Shared/DiskChangeCheck`, `Player/PlayerKey`, the encoder process handling of the removed renderer
(`git show 5a80475~1:Replay/Render/VideoEncoder.cs`), `GameCamera/Photo` backgrounds.

Constraints found during investigation:

- `Base/LegacyExtracts` deletes `Zetori/Tools/ffmpeg.exe` at startup, so the encoder lives elsewhere.
- `ZfxController` calls `camera.ResetProjectionMatrix()` around its jitter. Framing therefore uses
  field of view, aspect and physical lens shift, never a hand-built projection matrix.
- Nametags face `CameraManager.camera` (or the VR camera), not whichever camera renders.
- `MicOutput` reapplies lane volumes every frame, so ducking goes into its volume function.
- Photon's level meter reads after soundboard mixing, so mic level is measured inside `MicMix` first.
- There are no events for replay open, camera mode or AutoRef match start; poll them.

## Decisions

1. **Video encoder: FFmpeg supplied by the user.** Looked up at a configured path, then
   `Zetori/Encoder/ffmpeg.exe`, then `PATH`. Never downloaded or bundled, so nothing is
   redistributed. `-encoders` is probed and each hardware encoder is test-run once. Without FFmpeg,
   image-sequence export still works and the panel explains how to add it.
2. **Renders use the window camera, not a copy of it.** The job names a resolved source; the render
   takes exclusive control of the camera, points it at a render texture and restores it afterwards.
   ZFX, nametags and culling then behave as they do live. The window shows the last frame and progress.
3. **Every camera source is a pure function of replay time**, computed from recorded data: fixed pose,
   first person, third person (smoothing as a weighted average of earlier targets), camera web (the
   director's cuts precomputed from the range start) and named path. Preview, scrub and render call
   the same evaluation, so seeking gives the same picture as playing.
4. **Render clock** is `frame index / fps`. `Time.captureDeltaTime` keeps effects on that clock and
   `Time.timeScale = 0` holds it while the encoder or readback queue is full. Warm-up frames follow
   every cut and temporal history is reset.
5. **Recording format is unchanged.** New per-replay data goes in versioned sidecar files, so old
   recordings are never rewritten.
6. **Camera paths:** `.gcpath` stays readable and untouched; `<name>.gcpaths` holds several named
   paths and imports the old one on first load.
7. **Framing geometry** is one pure function from (source aspect, target aspect, mode, scale, offset)
   to (vertical field of view, lens shift, frame rectangle), used by live preview and export. Cropping
   is a narrower field of view with a shifted lens, so nothing is resampled or stretched. The live
   window widens its field of view when the target is wider than the window, so the darkened frame
   shows exactly what will be exported.
8. **OBS:** our own WebSocket 5 client on `ClientWebSocket`, no extra library. The password is
   encrypted with Windows DPAPI in `Zetori/Obs/credential.bin`, never in `CasterConfig`. Loopback
   hosts connect freely; any other host needs a confirmation. OBS settings are left out of presets.
9. **Ducking and mixer gains are runtime multipliers.** User volume settings are never written, so
   disabling or quitting needs no restore step beyond dropping the multiplier.
10. **HUD in exports:** canvases switch to camera space on a stacked overlay camera for the job, then
    switch back. The minimap texture is composited onto the frame.

## Features, files and responsibilities

New folders follow the layout rules; panel draw code goes in `UI/Panels/`. Pure files are added to
the test project's explicit list.

### Shared infrastructure
- `Shared/Geometry/`: `Float3`, `FloatQuaternion`, `CameraShot`, `UnityConversions` (the only Unity
  part).
- `Replay/Storage/ReplayFiles`: the one list of files that belong to a recording (`.gcpath`,
  `.gcpaths`, `.gcinfo`, `.gcmix`, thumbnail). Rename, duplicate, delete, import and export use it.
- `Replay/Storage/SidecarFile`: magic, version, atomic write, tolerant read (corrupt files are kept
  aside and reported, never overwritten silently).

### Replay library (`Replay/Library/`)
`ReplayHeaderReader` (duration, format and player count by skipping blocks), `ReplayInfo` +
`ReplayInfoFile` (`.gcinfo`: size and write time for invalidation, map, players, voice, highlights,
favourite, tags, description, last opened), `ReplayIndexer` (one background read at a time for old
files), `ReplayQuery` (pure search, filter, sort, pages), `LibrarySelection`, `ReplayLibrary`
(component; owns the list), `ThumbnailStore` (PNG cache in `Zetori/Thumbnails`), `ThumbnailCamera`
(short-lived camera copying the spectator view, never moving it), `TextureCache` (bounded, least
recently used). Panel `UI/Panels/Library/`. Modified: `ReplaySession`, `ReplayRecorder` (map name),
`ReplayFile`, `ReplaySaveQueue`, `ReplayRename`.

### Camera transitions (`GameCamera/Transitions/`)
`TransitionSettings`, `TransitionCurve` (cut, linear, eases, smooth, fade), `TransitionBlend` (pure:
from shot, live target, elapsed; retarget starts from the current output), `ClearanceSmoother` (pure:
pull in fast, ease out), `CameraObstruction` (sphere cast), `CameraBookmarks` (saved positions),
`TransitionStage` (restores the mode's unblended pose, runs the mode, blends). Modified:
`CameraManager`, `SpectatorCamera`, `WebCamera`.

### Path editor (`Replay/CameraPaths/`, `Replay/CameraPaths/Editing/`)
`PathKeyframe` (id, shot, interpolation, easing, handles, tension, look-at actor and offset),
`PathTrack` (named path: speed mode, loop range), `PathEvaluator` (linear, smooth Hermite,
centripetal Catmull-Rom, Bezier, hold, cut; monotone field of view; arc-length tables),
`PathLibrary` + `PathLibraryFile`, `PathHistory` (immutable snapshots for undo and redo),
`PathAutosave`, `TimelineView` (zoom, pan, frame and keyframe snapping), `TimelineSelection`,
`KeyframeEdits` (move, retime, duplicate, copy, paste, delete), `TimelineWindow` and
`KeyframeInspector` (IMGUI), `PathGizmos` (world lines, frustums, handles; hidden during renders).

### Framing and letterbox (`GameCamera/Framing/`)
`FramingAspect`, `FramingSolver` (pure), `SafeZone` presets, `SubjectFollow` (pure damping),
`LetterboxGeometry` (no bars when the frame is already wider), `LetterboxAnimation`,
`FramingStage` (applies lens to the window camera), `FramingOverlay` (guides and darkening, IMGUI),
`LetterboxOverlay`. Headset rendering is never touched.

### Mixer (`Replay/Mixer/`) and ducking (`Mic/Ducking/`)
`MixerState` (channel gains, mute, solo, effective gain), `MixerFile` (`.gcmix`), `SampleMeter` (peak
and RMS from recorded samples at the cursor), `SoftClip`, `MixerGain` (audio filter reading a
volatile gain), `ReplayMixer` (component). `DuckingEnvelope` (threshold, hysteresis, attack, hold,
release), `DuckingSettings`, `VoiceLevel` (from `MicMix`, or a chosen Windows input read on the main
thread), `Ducker` (component). Modified: `ReplayPuppet`, `TrackPlayer`, `PuppetCosmetics`,
`MicOutput`, `MicMix`.

### Render and export (`Replay/Export/`)
`RenderJob` (immutable snapshot of every setting), `RenderClock`, `RenderValidator`, `ShotSource`
(one per camera source), `RenderQueue` + `RenderQueueFile`, `RenderRunner` (state machine),
`RenderScene` (takes and restores camera, replay, time, audio, ZFX, HUD), `FrameReadback` (bounded
`AsyncGPUReadback`), `FrameWriter` (encoder or PNG sequence on a worker thread), `FFmpegLocator`,
`FFmpegProbe`, `FFmpegArguments`, `VideoEncoder`, `AudioMixdown` (chunked WAV), `OutputPath`
(naming; overwrite only after confirmation). Panels `UI/Panels/Export/`. Modified:
`ReplaySession` (externally driven player), `ZfxController` (quality override, governor off), `NameTag`.

### OBS (`Obs/`)
`ObsMessages` (encode and decode), `ObsAuthentication`, `ObsTransport` (interface plus socket),
`ObsClient` (handshake, requests by id, events, timeouts), `ObsBackoff`, `ObsStatus`,
`ObsCredentialStore`, `ObsEndpoint` (loopback rule), `ObsAutomation` (event edges with cooldown),
`ObsController` (component; main-thread queue). Panel `UI/Panels/Obs/`.

## Dependencies between features

```
Geometry ─┬─ Transitions
          ├─ Paths ──────┐
          └─ Framing ────┤
Sidecars ── Library      ├─ Render job ─ Encoder ─ Queue
         └─ Mixer ───────┤
Ducking ─────────────────┘        OBS (independent)
```

Order: sidecars and library, transitions, paths, framing, mixer, ducking, deterministic rendering,
encoding, queue, OBS, UI pass, optimisation, QA, release.

## Data ownership and lifecycle

| Data | Owner | Saved | Released |
| --- | --- | --- | --- |
| Replay info | `ReplayLibrary` | `.gcinfo` | With the list |
| Thumbnails | `ThumbnailStore` / `TextureCache` | PNG cache | Least recently used, and on panel close |
| Paths | `PathLibrary` | `.gcpaths` + autosave | On replay exit |
| Mixer | `ReplayMixer` | `.gcmix` | On replay exit |
| Render queue | `RenderQueue` | queue file, without secrets | Jobs that were running are marked interrupted |
| Temporary render files | `RenderRunner` | beside the output | Success, cancel, failure and next start |
| OBS password | `ObsCredentialStore` | DPAPI file | Cleared from memory after authentication |

## Threading

Unity APIs run on the main thread only. Worker threads: replay indexing, PNG and FFmpeg writing,
audio mixdown, OBS socket. They pass results back through queues drained in `Update`. Audio callbacks
read volatile floats, allocate nothing and call no Unity API. Every thread and process is cancelled
and joined in `OnShutdown`.

## Errors

Failures surface as a toast or a panel message with the reason, and are logged through `Log`
(`Log.*Once` in frame loops). A render that fails restores the scene before reporting. Output is
written to a temporary name and renamed on success.

## Interface

Desktop panels (all IMGUI through `IPanelSurface`): Camera group gets Transitions and Framing (with
a Letterbox fold); Replay Library (wide); the path timeline is a window opened from Replay; Voice
mixer; Export with a Queue fold; OBS; Ducking is a fold inside Soundboard. New `PanelId` members are
appended before `Count`; each gets an icon, description, hints and `PanelSettings` entries.

Headset: Camera tab adds Transitions and Framing; OBS gets record, replay-buffer save, scene switch
and status; export offers queue status and cancel. The timeline editor and library management stay
desktop only, and say so in the headset.

## Configuration

New sections only (`Transitions`, `Framing`, `Letterbox`, `Ducking`, `Export`, `OBS`); no key is
renamed, so no migration. OBS keys are excluded from presets and undo. New key binds go in
`KeyBinds.All` with a scope.

## Performance and memory

A disabled feature does no work per frame. No LINQ or allocation in frame loops. Library work is
paged; only visible thumbnails are decoded. Readback holds at most a few frames. Audio mixdown is
streamed. No directory scan per frame (`DiskChangeCheck`).

## Dependencies and licensing

No new runtime libraries. Tests add Newtonsoft.Json (MIT) from NuGet, matching the game's copy used
by the plugin. FFmpeg is an optional external program under its own licence, supplied by the user;
document it and its codec patent caveats. OBS WebSocket is spoken as a protocol only.

## Testing

xUnit for everything pure: geometry, curves and blends, clearance, path evaluation and editing,
timeline maths, path and sidecar files (including old, truncated and corrupt input), library query
and header reading, framing and letterbox geometry, mixer gains, ducking envelope, render clock,
validation, queue, FFmpeg arguments, WAV mixdown, OBS messages, authentication and client against a
fake transport. After each task: Release build and tests. Before each commit: `python Tools/verify.py`.

Nothing that needs the running game can be verified here. Those items are marked `[!]` in TODO.md and
listed in the in-game checklist written in phase 15.
