# Creator Update checklist

Specification: [CREATOR_UPDATE.md](CREATOR_UPDATE.md). Design: [IMPLEMENTATION_PLAN.md](IMPLEMENTATION_PLAN.md).

Status: `[ ]` pending, `[~]` in progress, `[x]` implemented and verified, `[!]` implemented, awaiting
in-game verification, `[B]` blocked.

## Continuation

| | |
| --- | --- |
| Current phase | Implementation finished; in-game verification outstanding |
| Current task | Run [IN_GAME_TESTING.md](IN_GAME_TESTING.md) |
| Last completed | Phases 9 to 14, documentation, version 2.1.0 |
| Next | Fix whatever the in-game checks find |
| Latest build | `python Tools/verify.py` passed, Release build 0 warnings |
| Latest tests | 1667 passed, 0 failed (baseline `c576031`: 1019) |
| Blockers | Runtime checks need the game and a running OBS |
| Resume from | This file, IN_GAME_TESTING.md, IMPLEMENTATION_PLAN.md, `git log` |

Nothing has been run in game. Outside Unity, the automatic FFmpeg download and offline cache worked,
and short H.264 and H.265 clips encoded and decoded with software and NVIDIA encoders. No OBS request
has been sent to a real server. Nothing has been pushed or released.

## Phase 1: investigation

- [x] Repository instructions and architecture
- [x] Historical renderer (`Replay/Render/` before `5a80475`)
- [x] Build and test baseline

## Phase 2: planning and shared infrastructure

- [x] CREATOR_UPDATE.md saved verbatim
- [x] IMPLEMENTATION_PLAN.md
- [x] TODO.md
- [x] Pure geometry types for testable camera maths
- [x] Versioned sidecar file helper for per-replay data
- [x] One list of a replay's associated files, used by rename, duplicate, delete, import

## Phase 3: replay library

- [!] Metadata without loading whole recordings (name, duration, date, size, players, format)
- [!] Map, voice, highlights, camera paths recorded in a per-replay info file
- [!] Older recordings indexed in the background, one at a time
- [!] Thumbnail on saving a new recording, without moving the live camera
- [!] Lazy thumbnail for older recordings when their replay is open
- [!] Custom thumbnail from the current replay frame, and regeneration
- [!] Thumbnail disk cache with invalidation on change, fallback image
- [!] Bounded thumbnail texture cache, released when unused
- [!] Grid view and compact list view
- [!] Search, filters, sort by date, duration, size, name
- [!] Favourites, descriptions, custom tags, recently opened
- [!] Rename, duplicate, multi-selection, bulk actions, delete confirmation
- [!] Open containing folder, import, export
- [!] Context menus
- [!] Storage usage
- [!] Pagination keeps thousands of replays responsive
- [!] Sidecars follow rename, duplicate and delete

## Phase 4: camera transitions

- [!] Cut, linear, ease-in, ease-out, ease-in-out, smooth, fade
- [!] Duration, easing, position, rotation and field-of-view smoothing settings
- [!] Spectated player, mode, web node, saved position, keyframe and VR camera mode changes
- [!] Starts from the rendered pose; interruption and retargeting; no drift or snapping
- [!] Camera collision avoidance and obstruction detection with configurable distance
- [!] Missing targets, scene changes, unavailable modes
- [!] Never moves the headset camera
- [!] Saved camera positions

## Phase 5: camera path editor

- [!] Path model: per-segment interpolation and easing, roll, field of view, handles, look-at
- [!] Linear, smooth, Catmull-Rom, Bezier, hold, cut; quaternion rotation; no unwanted overshoot
- [!] Constant-speed arc-length evaluation, playback speed, reverse and arbitrary seeking
- [!] Multiple named paths per replay; legacy `.gcpath` read and left untouched
- [!] Undo, redo, save, load, import, export, rename, duplicate
- [!] Automatic recovery of edits, non-destructive
- [!] Target tracking with offset, loop segments
- [!] Timeline: drag, zoom, pan, frame-accurate scrub, snapping
- [!] Timeline: selection, multi-selection, duplicate, copy, paste, delete, move, retime
- [!] Timeline: previous and next keyframe, markers, selection range, shortcuts, context menu, segment preview
- [!] Timeline stays usable with long recordings and many keyframes
- [!] Keyframe inspector with numeric editing and reset
- [!] World visualisation: path, keyframes, directions, frustums, handles, colour, opacity, quality, toggle
- [!] Visualisation excluded from renders and thumbnails
- [!] Render, preview and scrub share one evaluation

## Phase 6: framing and letterboxing

- [!] 16:9, 9:16, 4:5, 1:1, 21:9, display, custom
- [!] Horizontal and vertical offset, scale, reset, keybinds
- [!] Thirds, centre guides, safe zones (TikTok, Shorts, Reels, editable), guide colour and opacity
- [!] Darkening outside the frame, live preview
- [!] Subject-centred framing with damping
- [!] Crop mode and native-aspect mode, no distortion, projection preserved
- [!] Guides excluded from exports
- [!] Works with spectator, freecam, web, path and VR camera where compatible
- [!] Letterbox 2.35, 2.39, 2.40, custom; thickness, colour, opacity
- [!] Animated open and close with duration and easing, keybind, preview, reset
- [!] Optional in export; no double letterboxing; HUD kept clear of bars
- [!] Headset view never obstructed

## Phase 7: replay voice mixer

- [!] Channel per recorded player and local microphone, master, game sound effects
- [!] Volume, gain readout, mute, solo, reset one, reset all
- [!] Level meters and peak indicators without audio-thread allocations
- [!] Optional normalisation, clipping protection
- [!] Saved per replay, non-destructive, applied to export
- [!] Sync across seek, pause, step, speed, loop, reel, switching replays
- [!] Missing tracks, silent recordings, missing players, device changes
- [B] Environmental audio: the replay format does not record it, so it cannot be mixed. Documented

## Phase 8: audio ducking

- [!] Enable, threshold, reduction dB, attack, hold, release, hysteresis
- [!] Soundboard and replay audio ducked independently
- [!] Microphone input selection, live level meter, active indicator, test, presets, keybind
- [!] Never writes user volume settings; restores on disable, device change, stop, scene change, shutdown
- [!] No stored microphone audio

## Phase 9: deterministic rendering

- [!] Immutable render job capturing replay, range, camera, path, framing, letterbox, mixer, ZFX, HUD, output, encoder
- [!] Explicit sources: current, player, first person, third person, fixed, web, named path
- [!] Validation with reasons; never silently substitutes a camera
- [x] Explicit render clock from integer frame index
- [!] Puppets, camera, events and environment evaluated at the same timestamp
- [!] Warm-up frames, temporal history reset after cuts
- [!] Bounded asynchronous GPU readback with encoder backpressure
- [!] Restores camera, replay position, speed, pause, audio, ZFX, time settings, HUD

## Phase 10: encoding and export

- [!] Automatic FFmpeg setup on first MP4 render, verified offline cache and optional custom path
- [!] MP4, H.264, H.265, NVENC, AMF, Quick Sync, software fallback
- [!] Bitrate and quality modes, AAC audio
- [!] Image sequence export with optional transparency
- [!] Offline audio mix in bounded chunks, synchronised
- [!] Voices and hand taps panned and faded by where they are relative to the export camera
- [!] 720p to 4K, portrait, custom; 24, 30, 60, 120 fps; hardware and disk validation
- [!] Include or exclude HUD, nametags, minimap, scoreboard, broadcast graphics, voices, effects, letterbox, ZFX
- [!] ZFX quality override, supersampling, motion blur
- [!] Whole replay, range, highlight reel
- [!] Export panel: live preview, all settings, estimated size and duration, plain summary
- [!] Never overwrites without confirmation

## Phase 11: render management

- [!] Progress, frame, total, elapsed, remaining, speed
- [!] Pause, resume, cancel
- [!] Queue: add, remove, reorder, retry; sequential
- [!] Completion notification, open folder, errors
- [!] Temporary file, process, texture, buffer and camera cleanup on success, cancel, failure, quit

## Phase 12: OBS

- [!] OBS WebSocket 5 client: hello, identify, authentication, requests, events
- [!] Enable, host, port, password, test, reconnect with backoff, status, errors
- [!] Password protected with Windows DPAPI, never in config, presets or logs
- [!] Local by default; remote host needs an explicit confirmation
- [!] Record start, stop, pause, resume, duration, status, free disk space
- [!] Replay buffer start, stop, save
- [!] Stream start and stop with confirmation, duration, status, dropped frames, congestion
- [!] Scenes, current scene, transitions, duration
- [!] Opt-in automation from Zetori events, without loops
- [!] Headset controls
- [!] Fully asynchronous, clean shutdown

## Phase 13: interface integration

- [!] Panels, icons, groups, hints, reset entries, search index
- [!] Headset tabs for essential controls
- [!] Keybinds, config entries, presets, toasts
- [!] 720p to 4K layouts

## Phase 14: optimisation

- [!] Disabled features idle and release resources
- [!] No per-frame allocation in new hot paths
- [!] Bounded caches and queues, background file work

## Phase 15: quality assurance

- [x] Tests for framing, camera maths, path editing, library, mixer, ducking, OBS, rendering, configuration
- [~] Review of the whole change set: file actions, render pipeline, camera, thumbnails and panels reviewed; not every line of the rest
- [!] Edge cases from section 18
- [x] In-game checklist written

## Phase 16: release preparation

- [x] README, feature docs, third-party notices, changelog
- [x] Version 2.1.0
- [x] Final verification and report
