# Zetori 2.1 — The Creator Update

## PERSISTENT DEVELOPMENT INSTRUCTIONS

Before beginning implementation, save this entire specification as
`CREATOR_UPDATE.md` in the repository root.

Create and maintain the following files:

- `CREATOR_UPDATE.md` — The complete original specification.
- `TODO.md` — A comprehensive, persistent implementation checklist.
- `IMPLEMENTATION_PLAN.md` — Architecture, technical decisions, dependencies and implementation phases.

These files must allow another Codex session to continue development without requiring the original prompt or conversation history.

If any of these files already exist, inspect them before making changes. Preserve existing work and merge relevant requirements without destroying previous progress.

At the beginning of every subsequent session:

1. Read CREATOR_UPDATE.md.
2. Read IMPLEMENTATION_PLAN.md.
3. Read TODO.md.
4. Inspect the current repository state and previous changes.
5. Identify the next incomplete task.
6. Continue implementation automatically.

Throughout development:

- Update TODO.md after completing each meaningful task.
- Record important architectural decisions.
- Record build results, test results and remaining verification.
- Mark incomplete tasks accurately.
- Preserve progress before context limits or session interruptions.
- Never mark a feature complete simply because its interface exists.
- Never restart completed work unnecessarily.
- Never discard existing user changes.

Use the following task statuses:

- [ ] Pending
- [~] In progress
- [x] Implemented and verified
- [!] Implemented, awaiting in-game verification
- [B] Blocked, with the exact reason documented

Continue through every implementation phase autonomously.

Do not stop after planning, scaffolding, creating documentation or completing an individual phase. Continue until every achievable requirement has been implemented, integrated, reviewed and tested.

If the session ends before completion, leave the repository in a coherent, resumable state with an exact record of what remains.

---

# 1. ROLE AND PROJECT OBJECTIVE

You are a senior C# software engineer specialising in:

- Unity development
- BepInEx 5
- .NET Framework 4.8
- Real-time rendering
- HLSL shaders
- Cinematic camera systems
- Video encoding
- Audio processing
- VR development
- Performance optimisation
- Professional creative software
- Desktop and VR interface design

Your task is to comprehensively plan, architect, implement, integrate, optimise and test Zetori 2.1, internally referred to as the Creator Update.

Repository: https://github.com/g3nn3sis/Zetori

Zetori is an established C# BepInEx 5 plugin for Gorilla Tag containing:

- A custom rendering engine called ZFX.
- Desktop and VR interfaces.
- Replay recording and playback.
- Cinematic cameras.
- Camera webs.
- Keyframed camera paths.
- Broadcasting tools.
- AutoRef.
- Audio systems.
- Soundboard functionality.
- Configuration and preset management.
- Existing automated tests.

Treat this as a major production release of an established product.

The objective is to transform Zetori into a comprehensive content creation, cinematic production and broadcasting toolkit.

A user should be able to:

1. Record a match.
2. Browse their recordings through a visual replay library.
3. Open a recording.
4. Create cinematic camera movements.
5. Edit camera paths and transitions.
6. Mix individual player voices.
7. Apply ZFX and visual effects.
8. Configure cinematic or vertical framing.
9. Preview the exact intended output.
10. Export a finished video.

All of this should be possible from within Zetori.

Every feature in this specification is required unless a genuine technical limitation is identified and documented.

---

# 2. REPOSITORY INVESTIGATION

Before changing production code:

- Read AGENTS.md.
- Read CLAUDE.md.
- Read CONTRIBUTING.md.
- Read README.md.
- Read all relevant documentation.
- Inspect the existing project and solution files.
- Inspect the repository's build and verification scripts.
- Inspect existing tests.
- Understand the repository's naming conventions and coding standards.

Investigate the complete relevant architecture, including:

- BaseLoader
- ComponentHost
- ComponentOrder
- ObjectComponent
- Harmony patch registration
- CameraManager
- CameraWrapper
- Existing camera modes
- Camera Web
- Camera Path
- VR Camera
- ReplaySession
- ReplayRecorder
- ReplayPlayer
- Replay storage
- Replay timeline
- Replay highlights
- Replay Studio
- Replay voice recording
- Audio resources
- Soundboard
- Microphone management
- CasterConfig
- Preset management
- Undo and redo
- Keybind management
- Desktop UI
- In-game VR UI
- Notifications and toasts
- ZFX rendering
- Embedded resources
- File storage and migration
- Build and release infrastructure

Investigate historical commits containing previously removed functionality.

Specifically investigate the old rendering implementation preceding:

5a80475ea9a18bfee9a193be47745f434c972ec4

The previous renderer created a separate rendering camera which copied the currently active camera during rendering.

The user removed this because it was unclear which camera, camera mode or keyframed path would actually be exported.

Understand its previous architecture, implementation, limitations, dependencies and removal.

Reuse sound engineering decisions where appropriate, but do not blindly restore deleted implementations.

Establish an initial build and test baseline.

Record pre-existing build failures separately from regressions introduced during this update.

---

# 3. IMPLEMENTATION PLANNING

Create IMPLEMENTATION_PLAN.md before substantial implementation.

The plan must cover:

- Existing architecture.
- Reusable components.
- Required architectural changes.
- Individual features.
- Feature dependencies.
- Proposed new files and classes.
- Existing files requiring modification.
- Responsibilities of each component.
- Data ownership.
- Resource lifecycle.
- Desktop UI layouts.
- VR interaction flows.
- Performance considerations.
- Memory management.
- Threading requirements.
- Unity main-thread restrictions.
- Replay compatibility.
- Configuration migration.
- External dependencies.
- Dependency licensing.
- Error handling.
- Automated testing.
- In-game testing.
- Implementation order.
- Acceptance criteria.

Create TODO.md containing every individual requirement from this specification.

Break large tasks into independently implementable and verifiable subtasks.

Identify dependencies between features before beginning development.

After completing the plan, immediately proceed with implementation.

Do not wait for approval between ordinary development phases.

---

# 4. VERTICAL FRAMING

Implement a complete aspect ratio and vertical content creation system.

## Aspect ratios

Support:

- 16:9 landscape
- 9:16 portrait
- 4:5 portrait
- 1:1 square
- 21:9 ultrawide
- Original display ratio
- Custom aspect ratios

## Framing controls

Implement:

- Adjustable horizontal framing offset.
- Adjustable vertical framing offset.
- Adjustable framing scale.
- Rule-of-thirds guides.
- Centre guides.
- Configurable safe zones.
- TikTok safe-zone preset.
- YouTube Shorts safe-zone preset.
- Instagram Reels safe-zone preset.
- Adjustable guide colour.
- Adjustable guide opacity.
- Configurable darkening outside the selected frame.
- Live framing preview.
- Optional automatic subject-centred framing.
- Adjustable tracking damping.
- Smooth target tracking.
- Reset controls.
- Configurable keybinds.

Safe-zone presets should be editable so they remain useful when platform interfaces change.

## Rendering behaviour

Support both:

- Cropping an existing composition.
- Rendering a native output aspect ratio.

The preview must accurately represent the final exported composition.

Correctly preserve:

- Camera projection.
- Field of view.
- Aspect ratio.
- Subject position.
- Image proportions.

Never stretch or distort footage.

Framing guides must be excluded from exported footage by default.

Ensure the feature integrates with existing spectator cameras, Freecam, Camera Web, keyframed paths and compatible VR camera functionality.

---

# 5. CINEMATIC LETTERBOXING

Implement professional cinematic letterboxing.

## Presets

- 2.35:1
- 2.39:1
- 2.40:1
- Custom cinematic ratios

## Controls

- Adjustable bar thickness.
- Adjustable bar colour.
- Adjustable opacity.
- Animated opening.
- Animated closing.
- Configurable transition duration.
- Configurable easing.
- Toggle keybind.
- Live preview.
- Reset controls.
- Optional inclusion in exported footage.

Correctly handle:

- Vertical content.
- Existing framing settings.
- Different screen resolutions.
- Window resizing.
- HUD placement.
- Scoreboards.
- Broadcast overlays.
- Native aspect ratio rendering.

Prevent unintended double letterboxing, cropping and overlapping bars.

Letterboxing should affect the intended spectator or recording output.

It must not obstruct the player's actual headset view by default.

---

# 6. CAMERA TRANSITIONS

Develop a professional camera transition system integrated with the existing CameraManager.

## Supported transitions

- Between spectated players.
- Between first-person and third-person cameras.
- Between spectator and Freecam.
- Between Camera Web nodes.
- Between saved camera positions.
- Between compatible camera modes.
- Between keyframed camera positions.
- Between compatible VR recording camera modes.

## Transition types

- Instant cut.
- Linear.
- Ease-in.
- Ease-out.
- Ease-in-out.
- Smooth cinematic interpolation.
- Optional fade transition.

## Configuration

- Transition duration.
- Position smoothing.
- Rotation smoothing.
- Field-of-view smoothing.
- Adjustable easing.
- Camera collision avoidance.
- Configurable collision distance.
- Obstruction detection.
- Transition interruption.
- Mid-transition retargeting.

## Technical requirements

- Quaternion-based rotation interpolation.
- Frame-rate-independent movement.
- Stable interpolation at different frame rates.
- Smooth FOV changes.
- Accurate final camera position.
- No accumulated interpolation drift.
- No unwanted rotation.
- No unnecessary camera snapping.

Transitions must begin from the camera's actual current rendered pose.

If a transition is interrupted, the next transition must begin from its current interpolated position.

Handle disappearing players, invalid targets, scene changes and unavailable camera modes gracefully.

Camera collision avoidance should prevent obvious clipping through walls, trees and scenery without introducing excessive shaking.

Never manipulate the player's actual headset pose to perform cinematic transitions.

---

# 7. ADVANCED CAMERA PATH EDITOR

Expand the existing camera path functionality into a professional timeline-based cinematic editor.

Preserve existing compatible functionality.

## 7.1 Timeline

Implement:

- Draggable keyframes.
- Timeline zooming.
- Timeline panning.
- Frame-accurate scrubbing.
- Playhead snapping.
- Keyframe selection.
- Multi-selection.
- Keyframe duplication.
- Copy and paste.
- Keyframe deletion.
- Keyframe movement.
- Adjustable timestamps.
- Previous keyframe controls.
- Next keyframe controls.
- Timeline markers.
- Visible selection ranges.
- Keyboard shortcuts.
- Context menus.
- Segment previews.

Ensure the timeline remains usable for long recordings and large numbers of keyframes.

## 7.2 Keyframe inspector

Allow editing of:

- Position X.
- Position Y.
- Position Z.
- Rotation.
- Camera roll.
- Field of view.
- Timestamp.
- Interpolation type.
- Easing.
- Smoothing parameters.
- Optional look-at target.
- Target offset.
- Transition duration where applicable.

Changes should immediately update the preview.

Provide reset controls and precise numerical editing.

## 7.3 Camera interpolation

Support:

- Linear interpolation.
- Smooth interpolation.
- Catmull-Rom splines.
- Cubic Bézier interpolation.
- Editable Bézier handles.
- Quaternion rotation interpolation.
- Per-segment easing.
- Optional constant-speed movement.
- Adjustable path playback speed.
- Smooth FOV interpolation.
- Hold keyframes.
- Instant cuts.

Handle:

- Identical timestamps.
- Duplicate positions.
- Extreme rotations.
- Empty paths.
- Single-keyframe paths.
- Missing targets.
- Reverse playback.
- Arbitrary timeline seeking.

Avoid interpolation overshoot where it would cause unwanted movement.

Implement appropriate arc-length evaluation for constant-speed spline movement.

## 7.4 Path visualisation

- Draw camera paths within the world.
- Display keyframe positions.
- Display camera viewing direction.
- Highlight selected keyframes.
- Display editable handles where practical.
- Configurable path colours.
- Adjustable opacity.
- Adjustable path visualisation quality.
- Toggle visualisation.
- Display camera frustums where useful.

Exclude all editor visualisations from final video renders.

## 7.5 Editing and storage

Implement:

- Undo and redo.
- Save and load.
- Import and export.
- Rename.
- Duplicate.
- Multiple named camera paths per replay.
- Backwards compatibility with existing .gcpath files.
- Optional target tracking.
- Loop selected path segments.
- Automatic recovery of unsaved edits.
- Non-destructive editing.

Camera path evaluation must be driven by replay timestamps.

The same timestamp and path configuration must produce the same camera pose during preview, playback, seeking and video rendering.

---

# 8. REPLAY VOICE MIXER

Implement a dedicated replay audio mixing interface.

Investigate the existing replay audio architecture before making changes.

## Mixer functionality

- Individual channels for recorded players.
- Individual player volume sliders.
- Individual mute controls.
- Individual solo controls.
- Local microphone channel.
- Master replay volume.
- Environmental audio controls where recorded data exists.
- Recorded sound-effect controls where source data exists.
- Live audio level meters.
- Peak indicators.
- Optional automatic volume normalisation.
- Adjustable gain.
- Clipping protection.
- Reset individual channels.
- Reset all channels.
- Save mixer settings per replay.
- Apply mixer settings during export.

## Interface

Create a clean mixer layout with:

- Player names.
- Player colour indicators.
- Volume controls.
- Numerical gain values.
- Mute and solo buttons.
- Responsive audio meters.
- Clear inactive-channel states.

## Synchronisation

Ensure audio remains synchronised during:

- Normal playback.
- Seeking.
- Pausing.
- Frame stepping.
- Playback speed changes.
- Looping.
- Clip trimming.
- Highlight playback.
- Video rendering.
- Switching recordings.

Replay audio editing must remain non-destructive.

Do not permanently modify the original audio recordings.

Handle:

- Missing voice tracks.
- Unsupported historical recordings.
- Different sample rates.
- Different channel layouts.
- Silent recordings.
- Missing players.
- Interrupted playback.
- Audio device changes.

Avoid memory allocations in audio-critical callbacks.

Avoid unsafe Unity API access from audio threads.

Do not reconstruct or fabricate missing audio.

---

# 9. AUDIO DUCKING

Implement configurable automatic audio ducking.

When microphone activity is detected, selected audio sources should smoothly reduce their volume and recover when speech stops.

## Required controls

- Enable and disable.
- Microphone activity detection.
- Configurable activation threshold.
- Configurable reduction in decibels.
- Attack time.
- Hold time.
- Release time.
- Hysteresis.
- Independent soundboard ducking.
- Independent replay audio ducking.
- Configurable microphone input.
- Live microphone level meter.
- Visual indication when ducking is active.
- Test controls.
- Sensible default presets.
- Optional keybind.

## Technical requirements

Integrate with existing microphone device management.

Use stable level detection and smoothing.

Prevent rapid activation and deactivation around the threshold.

Avoid audible volume pumping where possible.

Ensure ducking never permanently modifies user volume settings.

Correctly restore expected audio levels when:

- Ducking is disabled.
- Microphone input changes.
- A recording ends.
- Playback stops.
- The scene changes.
- Zetori shuts down.

Do not introduce unnecessary microphone recording or persistent voice storage for activity detection.

---

# 10. REPLAY LIBRARY

Redesign the replay browsing experience into a polished, efficient media library.

## 10.1 Thumbnails

Implement:

- Automatically generated replay thumbnails.
- Thumbnail generation when saving new recordings.
- Lazy thumbnail generation for older recordings.
- Custom thumbnail selection from replay timestamps.
- Thumbnail regeneration.
- Local thumbnail caching.
- Cache invalidation when recordings change.
- Fallback images for missing thumbnails.
- Memory-efficient texture loading.
- Automatic release of unused thumbnails.

Thumbnail generation must not unexpectedly interrupt live gameplay, load a replay into an active match or change the user's current camera.

For older recordings, generate thumbnails when a suitable replay scene is available rather than disrupting gameplay.

## 10.2 Replay metadata

Display:

- Replay name.
- Duration.
- Recording date.
- Map.
- Player count.
- File size.
- Voice availability.
- Camera path availability.
- Favourite status.
- Available highlights.
- Relevant replay format information.

## 10.3 Library controls

Implement:

- Grid view.
- Compact list view.
- Search.
- Filtering.
- Sorting by date.
- Sorting by duration.
- Sorting by size.
- Sorting by name.
- Favourite recordings.
- Rename recordings.
- Duplicate recordings.
- Multi-selection.
- Bulk management.
- Delete confirmation.
- Open containing folder.
- Import and export.
- Context menus.
- Storage usage indicator.
- Recently opened recordings.
- Custom descriptions.
- Custom tags.

Use lazy loading, pagination or virtualisation where appropriate.

The library must remain responsive with hundreds or thousands of replay files.

Do not load entire recordings into memory simply to display metadata.

Maintain correct associations between:

- Replay files.
- Camera paths.
- Thumbnails.
- Mixer settings.
- Editing metadata.
- Custom tags.

Renaming, duplicating and deleting recordings must handle associated files correctly.

---

# 11. OBS STUDIO INTEGRATION

Implement native OBS Studio integration through OBS WebSocket 5.x.

Consult the current official OBS WebSocket documentation.

Use maintained compatible dependencies where appropriate.

## 11.1 Connection management

- Enable and disable integration.
- Configurable local host.
- Configurable port.
- Password authentication.
- Connection testing.
- Automatic reconnection.
- Configurable retry behaviour.
- Connection status.
- Clear error handling.
- Secure credential storage.

Default to local connections.

Never store OBS credentials in exported presets, logs, diagnostics or plain-text configuration files.

Do not silently connect to arbitrary remote hosts.

OBS integration must remain optional.

Zetori must function normally when OBS is closed, disconnected or not installed.

## 11.2 Recording controls

- Start recording.
- Stop recording.
- Pause recording.
- Resume recording.
- Display recording duration.
- Display recording status.
- Display remaining recording storage where supported.
- Start replay buffer.
- Stop replay buffer.
- Save replay buffer.

## 11.3 Streaming controls

- Start streaming with explicit confirmation.
- Stop streaming with confirmation.
- Display streaming duration.
- Display stream status.
- Display dropped frames.
- Display connection quality where supported.

Never automatically broadcast or publish footage without explicit user action.

## 11.4 Scene management

- Retrieve available OBS scenes.
- Switch scenes.
- Display active scene.
- Retrieve available transitions.
- Select scene transitions.
- Configurable transition duration.
- Optional automatic scene switching.

Support opt-in scene automation based on:

- Replay opened.
- Replay closed.
- AutoRef match started.
- AutoRef match ended.
- Camera mode changed.
- Recording started.
- Recording stopped.

Prevent feedback loops between OBS events and Zetori actions.

## 11.5 VR integration

Allow users to operate essential OBS controls directly from the existing headset interface.

Include:

- Recording status.
- Recording duration.
- Start and stop recording.
- Replay buffer saving.
- Scene switching.
- Connection status.

Keep all networking asynchronous.

Marshal relevant UI updates safely onto the Unity main thread.

Disconnect and release resources correctly during shutdown.

---

# 12. PROFESSIONAL VIDEO RENDERING SYSTEM

This is one of the most important components of the Creator Update.

Reintroduce video rendering as a redesigned, reliable and transparent export system.

The previous implementation left users uncertain about which camera would be rendered.

The new implementation must explicitly establish exactly what the output will contain.

## 12.1 Export interface

Create a dedicated export window containing:

- Live render preview.
- Output filename.
- Output directory.
- Camera source.
- Resolution.
- Aspect ratio.
- Frame rate.
- Video codec.
- Quality.
- Bitrate.
- Audio configuration.
- Start timestamp.
- End timestamp.
- Estimated file size.
- Estimated video duration.
- Rendering options.
- Start Render button.
- Add to Queue button.

Always display a clear export summary.

Example:

Camera: Keyframed Path — Forest Cinematic
Resolution: 3840 × 2160
Frame Rate: 60 FPS
Duration: 01:24.500
Audio: Custom Mix
ZFX: Cinematic
Output: MP4

The user must understand exactly what will be rendered before pressing the render button.

## 12.2 Camera source selection

Explicitly support:

- Current camera.
- Selected spectator player.
- First-person spectator.
- Third-person spectator.
- Fixed Freecam position.
- Camera Web.
- Named keyframed camera path.

Each source must clearly explain its behaviour.

Fixed Freecam:
Remain at the captured camera position and orientation.

First-Person Spectator:
Follow the selected recorded player's first-person perspective.

Third-Person Spectator:
Follow the selected recorded player using configured camera offsets.

Camera Web:
Use the selected camera web and configured director behaviour.

Keyframed Path:
Follow the selected named path's camera positions, rotations, FOV and interpolation settings.

Current Camera:
Capture the current camera configuration and resolve its active behaviour into an explicit render source.

Do not silently substitute camera modes.

Do not automatically assume that saved keyframes should be used.

Do not render an unrelated camera because the selected source becomes unavailable.

Validate missing targets, missing web configurations and invalid paths before rendering begins.

Provide appropriate explanations when a source cannot be used.

The preview and final render must share the same camera evaluation and projection logic.

## 12.3 Resolution and frame rates

Support:

- 1280 × 720.
- 1920 × 1080.
- 2560 × 1440.
- 3840 × 2160.
- Portrait equivalents.
- Custom resolutions.
- 24 FPS.
- 30 FPS.
- 60 FPS.
- 120 FPS.

Validate:

- GPU capabilities.
- Maximum texture dimensions.
- Encoder capabilities.
- Output dimensions.
- Aspect ratio.
- Frame rate.
- Available storage.
- Output directory permissions.
- Output filename.

Adapt supported options to the available hardware.

## 12.4 Video encoding

Implement:

- MP4 output.
- H.264 encoding.
- H.265 where available.
- Configurable video bitrate.
- Quality-based encoding.
- AAC audio where supported.
- NVIDIA NVENC where available.
- AMD AMF where available.
- Intel Quick Sync where available.
- Software encoding fallback.

Investigate appropriate encoding solutions, including the previous FFmpeg implementation.

Review compatibility and distribution licensing before selecting dependencies.

Avoid unnecessarily increasing the main plugin DLL size.

Avoid mandatory encoder dependencies for users who never render video.

Do not silently download or execute third-party binaries.

Provide clear setup guidance for unavailable encoders and optional dependencies.

Ensure encoder processes are correctly managed, monitored and terminated.

## 12.5 Rendering settings

Support:

- Include or exclude HUD.
- Include or exclude nametags.
- Include or exclude minimap.
- Include or exclude scoreboard.
- Include or exclude broadcast graphics.
- Include or exclude recorded voices.
- Include or exclude recorded sound effects.
- Apply replay voice mixer settings.
- Apply cinematic letterboxing.
- Apply selected aspect ratio.
- Apply framing offsets.
- Include or exclude ZFX.
- Export-specific ZFX quality overrides.
- Optional supersampling.
- Optional cinematic motion blur.
- Optional transparent image-sequence export where supported.
- Whole replay rendering.
- Selected timestamp range.
- Highlight-reel export.

Always exclude:

- Zetori configuration menus.
- Editing controls.
- Camera path visualisations.
- Keyframe handles.
- Editor timelines.
- Export interface.
- Unrelated notifications.
- Mouse cursor.

## 12.6 Deterministic rendering architecture

Create a deterministic offline replay rendering pipeline.

The rendering pipeline must:

- Advance using precise output frame timestamps.
- Evaluate recorded player poses at each requested timestamp.
- Evaluate camera state at the identical timestamp.
- Evaluate replay events consistently.
- Synchronise recorded environmental state where available.
- Maintain audio and video synchronisation.
- Avoid relying on real-time gameplay frame rates.
- Correctly handle temporal effects.
- Reset temporal history after camera cuts.
- Reset temporal history after discontinuous seeking.
- Support appropriate warm-up frames.
- Use bounded frame buffers.
- Apply encoder backpressure.
- Use asynchronous GPU readback where supported.
- Avoid unnecessary per-frame managed allocations.
- Prevent memory usage from growing with video duration.
- Keep Unity rendering operations on the correct thread.

Use an explicit render clock.

Ensure preview, frame stepping, scrubbing and final rendering share compatible timestamp evaluation.

Do not make rendering depend on how quickly the computer can encode frames.

Do not promise genuine additional recorded motion detail when exporting at a higher frame rate than the source recording. Use appropriate interpolation.

## 12.7 Independent render configuration

Create an immutable render-job configuration capturing all relevant settings when a render is queued.

Capture:

- Replay identity.
- Selected range.
- Camera source.
- Camera path.
- Camera settings.
- Transition settings.
- Framing settings.
- Letterboxing settings.
- Audio mixer settings.
- ZFX settings.
- HUD settings.
- Output settings.
- Encoder settings.

Changing settings elsewhere must not silently alter an already queued render.

Avoid permanently modifying gameplay configuration during export.

## 12.8 Progress and queue management

Implement:

- Progress bar.
- Current frame.
- Total frame count.
- Elapsed time.
- Estimated remaining time.
- Encoding speed.
- Pause and resume where supported.
- Cancel rendering.
- Queue multiple exports.
- Remove queued jobs.
- Reorder queued jobs.
- Retry failed jobs.
- Per-job settings.
- Completion notifications.
- Open output folder.
- Detailed error messages.
- Safe cleanup of incomplete temporary files.

Rendering jobs should execute sequentially unless parallel execution is explicitly proven safe and beneficial.

Do not block the interface unnecessarily.

Clearly explain when rendering requires exclusive access to replay playback or the Unity scene.

## 12.9 Recovery and cleanup

Every completed, cancelled or failed render must correctly restore:

- Previous camera mode.
- Previous camera transform.
- Previous replay position.
- Previous playback speed.
- Previous paused state.
- Previous audio state.
- Previous ZFX settings.
- Previous render textures.
- Previous time settings.
- Previous HUD visibility.
- Other temporarily modified runtime settings.

Clean up:

- Temporary files.
- GPU resources.
- Render textures.
- Native buffers.
- Encoder processes.
- Event subscriptions.
- Background workers.
- Temporary audio resources.
- Additional cameras.

Never overwrite existing output files without confirmation.

Never destroy original replay recordings or camera paths.

---

# 13. UI AND UX REQUIREMENTS

All new functionality must feel like a natural extension of Zetori.

Use the existing UI architecture, design language and components.

Preserve:

- Existing typography.
- Existing colour systems.
- Existing themes.
- Existing desktop panel styles.
- Existing visual hierarchy.
- Existing spacing conventions.
- Existing VR interaction patterns.
- Existing tooltip conventions.
- Existing notifications.

Do not introduce a disconnected secondary UI framework.

Do not introduce unnecessary dependencies for interface development.

## Recommended interface organisation

### Camera

- Existing camera controls.
- Camera transitions.
- Framing.
- Letterboxing.

### Replay Library

- Thumbnails.
- Search.
- Sorting.
- Filters.
- Recording management.
- Storage information.

### Replay Studio

- Playback.
- Timeline.
- Highlights.
- Camera paths.
- Keyframe inspector.
- Voice mixer.
- Export controls.

### Render Queue

- Active render.
- Pending jobs.
- Completed jobs.
- Failed jobs.
- Output management.

### OBS

- Connection.
- Recording.
- Streaming.
- Replay buffer.
- Scene management.
- Automation.

### Soundboard

- Existing soundboard controls.
- Audio ducking.
- Microphone activity controls.

## General interface standards

Provide:

- Consistent icons.
- Clear labels.
- Helpful tooltips.
- Context-sensitive controls.
- Disabled states with explanations.
- Sensible defaults.
- Progressive disclosure of advanced controls.
- Reset buttons.
- Confirmation for destructive operations.
- Keyboard shortcuts.
- Responsive layouts.
- Appropriate VR interaction targets.
- Clear loading states.
- Clear error states.
- Smooth and purposeful interactions.

Do not create a separate panel for every minor setting.

Group related functionality intelligently.

Avoid excessive scrolling, duplicated controls, oversized panels, excessive explanatory text and unnecessary visual clutter.

Test layouts from 720p through 4K.

Ensure compatibility with existing UI scaling and desktop panel styles.

Support essential controls in VR while keeping complex timeline editing optimised for desktop.

---

# 14. ARCHITECTURE AND CODE QUALITY

Preserve established repository conventions unless there is a clear engineering justification for changing them.

Required standards:

- Strongly typed C#.
- Existing .NET Framework 4.8 compatibility.
- Existing BepInEx 5 compatibility.
- Existing Unity version compatibility.
- Existing nullable-reference conventions.
- Warnings treated as errors.
- Clear responsibility separation.
- Cohesive classes.
- Consistent naming.
- Explicit resource ownership.
- Reusable components.
- Deterministic cleanup.
- Appropriate error handling.

Keep UI code separate from feature implementation.

Prefer pure, testable C# for:

- Interpolation.
- Timeline calculations.
- Audio calculations.
- Configuration models.
- Aspect ratio calculations.
- Render scheduling.
- File format handling.
- Queue management.

Avoid:

- Oversized classes.
- Unnecessary abstractions.
- Duplicate implementations.
- Unnecessary libraries.
- Excessive comments.
- Excessive blank lines.
- Dead code.
- Per-frame LINQ in performance-critical code.
- Repeated expensive reflection.
- Unbounded caches.
- Unbounded queues.
- Unnecessary polling.
- Blocking network calls on the Unity main thread.
- Unsafe background access to Unity objects.

Every runtime resource must have a clearly defined owner and cleanup path.

Correctly dispose of:

- Textures.
- Render targets.
- Audio resources.
- Native buffers.
- Streams.
- Processes.
- Cancellation tokens.
- Network connections.
- Event listeners.

Handle:

- Scene changes.
- Map changes.
- Headset connections.
- Headset disconnections.
- Application shutdown.
- Plugin teardown.
- Repeated feature activation.
- Repeated feature deactivation.

Do not introduce unrelated refactors.

Do not remove unrelated existing functionality.

Do not modify or redistribute proprietary game assemblies.

---

# 15. PERFORMANCE AND OPTIMISATION

Zetori runs inside a VR game.

Performance is a core requirement.

All new features must be designed to minimise their effect on ordinary gameplay.

When disabled or unused, expensive features should remain inactive and release unnecessary resources.

Specifically:

- Do not continuously render replay thumbnails.
- Do not continuously update hidden editor previews.
- Do not maintain unnecessary render textures.
- Do not scan large replay directories every frame.
- Do not decode entire recordings for metadata.
- Do not perform synchronous encoding during gameplay.
- Do not continuously reconnect to disabled OBS integrations.
- Do not introduce unnecessary per-frame allocations.
- Cache reusable rendering and audio resources.
- Throttle non-critical UI updates.
- Use bounded caches and queues.
- Use appropriate asynchronous file operations.

Separate:

- Gameplay performance.
- Editor performance.
- Offline export performance.

Offline exports may prioritise quality over real-time performance.

Normal gameplay must retain its existing performance characteristics as closely as possible.

Measure performance wherever the available environment permits.

Document measurements honestly.

---

# 16. CONFIGURATION AND DATA COMPATIBILITY

Integrate relevant settings into Zetori's existing configuration and preset architecture.

Support:

- Persistent user preferences.
- Existing presets where appropriate.
- Configurable keybinds.
- Per-replay editing metadata.
- Per-replay voice mixer settings.
- Named camera paths.
- Versioned data formats.
- Backwards-compatible loading.
- Graceful handling of corrupt files.
- Safe file replacement.
- Data recovery.
- Migration where necessary.

Do not store sensitive information in shareable presets.

Maintain compatibility with existing:

- .gcreplay recordings.
- .gcpath camera paths.
- Camera Web files.
- Configuration files.
- Presets.
- Saved looks.

Never destructively migrate existing user recordings.

When a new file format is required, implement version detection and appropriate compatibility handling.

Use safe temporary file writes and atomic replacement where supported.

Ensure interrupted writes do not unnecessarily destroy existing data.

---

# 17. AUTOMATED TESTING

Use and expand the existing automated test infrastructure.

Implement meaningful tests covering:

## Framing

- Aspect ratio calculations.
- Portrait framing.
- Landscape framing.
- Custom ratios.
- Framing offsets.
- Safe-zone geometry.
- Letterbox geometry.

## Camera systems

- Position interpolation.
- Quaternion interpolation.
- Camera transitions.
- Interrupted transitions.
- Camera path evaluation.
- Single-keyframe paths.
- Duplicate timestamps.
- Constant-speed movement.
- Bézier evaluation.
- Catmull-Rom evaluation.
- Timeline snapping.
- Keyframe editing.
- Undo and redo.
- Deterministic timestamp evaluation.

## Replay Library

- Replay metadata handling.
- Existing file compatibility.
- Thumbnail cache invalidation.
- Sorting.
- Searching.
- Filtering.
- Associated file management.
- Renaming and duplication.
- Corrupt metadata recovery.

## Audio

- Mixer gain calculation.
- Solo behaviour.
- Mute behaviour.
- Clipping prevention.
- Volume normalisation.
- Audio ducking envelopes.
- Attack and release timing.
- Sample-rate handling.
- Audio synchronisation.

## OBS

- Connection state.
- Message handling.
- Authentication through established libraries.
- Request and response matching.
- Disconnection handling.
- Reconnection behaviour.
- Error reporting.
- Prevention of automation loops.

## Rendering

- Render-job validation.
- Camera source selection.
- Frame scheduling.
- Frame counts.
- Timestamp precision.
- Output dimensions.
- Audio duration.
- Audio synchronisation.
- Immutable render settings.
- Queue management.
- Cancellation.
- Error recovery.
- Resource cleanup.

## Configuration

- Serialisation.
- Deserialisation.
- Migration.
- Missing values.
- Invalid values.
- Backwards compatibility.
- Preset integration.

Use deterministic tests wherever possible.

Do not add meaningless tests merely to increase the reported test count.

---

# 18. EDGE CASES AND FAILURE HANDLING

Explicitly investigate and handle:

- Empty recordings.
- Corrupt recordings.
- Missing recordings.
- Deleted replay files.
- Missing players.
- Missing cosmetics.
- Missing camera paths.
- Empty camera paths.
- Single-keyframe paths.
- Invalid timestamps.
- Very short recordings.
- Very long recordings.
- Missing voice tracks.
- Silent audio.
- Different audio sample rates.
- Disconnected microphones.
- Changed audio devices.
- OBS closing unexpectedly.
- OBS authentication failure.
- Encoder startup failure.
- Encoder termination.
- Unsupported hardware encoding.
- Unsupported resolutions.
- Insufficient GPU memory.
- Insufficient disk space.
- Invalid filenames.
- Locked output files.
- Duplicate output filenames.
- Application shutdown during export.
- Scene changes during editing.
- Headset connection changes.
- Repeated editor opening and closing.
- Cancellation during every major rendering stage.

Failures must provide actionable error messages.

Do not leave disabled controls, broken cameras, altered audio levels, leaked processes or permanently modified game settings after an error.

---

# 19. BUILD AND VERIFICATION

Follow all repository-specific build and verification instructions.

Use the repository's documented build commands, including:

```bash
dotnet build Zetori.csproj -c Release --nologo
```

Run the appropriate existing test projects and verification scripts.

After each meaningful implementation phase:

1. Review the code changes.
2. Build the project where supported.
3. Run relevant automated tests.
4. Investigate failures.
5. Fix introduced regressions.
6. Review resource management.
7. Update TODO.md.
8. Continue to the next phase.

Target zero introduced compiler errors, warnings and test failures.

If the environment lacks Gorilla Tag, Unity, BepInEx assemblies, Windows-specific dependencies or another required runtime:

- Identify the exact missing dependency.
- Investigate available repository-supported alternatives.
- Run all independent tests that remain possible.
- Continue implementing unrelated functionality.
- Perform appropriate static verification.
- Document remaining in-game verification requirements.

Never claim that in-game functionality has been tested when it has not.

Never fake successful builds or test results.

Do not weaken existing verification rules merely to make the build appear successful.

---

# 20. IMPLEMENTATION ORDER

Use the following implementation order unless repository investigation establishes a technically superior dependency order.

PHASE 1 — Investigation

- Repository architecture.
- Existing documentation.
- Historical rendering implementation.
- Build baseline.
- Test baseline.

PHASE 2 — Planning and shared infrastructure

- Persistent specification.
- Implementation plan.
- Complete development checklist.
- Shared configuration.
- Shared data models.
- Shared lifecycle infrastructure.

PHASE 3 — Replay Library

- Metadata.
- Thumbnails.
- Caching.
- Searching.
- Filtering.
- Recording management.

PHASE 4 — Camera transitions

- Interpolation.
- Transition controller.
- Camera integration.
- Collision avoidance.

PHASE 5 — Advanced Camera Path Editor

- Camera path data.
- Interpolation.
- Timeline.
- Inspector.
- Visualisation.
- Editing.
- Persistence.

PHASE 6 — Framing

- Vertical framing.
- Aspect ratios.
- Safe zones.
- Cinematic letterboxing.
- Preview integration.

PHASE 7 — Replay Voice Mixer

- Audio channels.
- Mixing.
- Metering.
- Persistence.
- Playback integration.

PHASE 8 — Audio Ducking

- Activity detection.
- Envelope calculation.
- Soundboard integration.
- Replay integration.

PHASE 9 — Deterministic rendering

- Render-job models.
- Camera source resolution.
- Replay evaluation.
- Render clock.
- Frame capture.
- State restoration.

PHASE 10 — Video encoding and export

- Encoder integration.
- Audio mixing.
- Audio synchronisation.
- Export settings.
- Exact render preview.
- Output validation.

PHASE 11 — Render management

- Progress.
- Queue.
- Cancellation.
- Error handling.
- Recovery.
- Cleanup.

PHASE 12 — OBS integration

- WebSocket connection.
- Recording.
- Streaming.
- Replay buffer.
- Scenes.
- Automation.

PHASE 13 — Complete interface integration

- Desktop layouts.
- VR controls.
- Keybinds.
- Configuration.
- Notifications.
- Presets.

PHASE 14 — Optimisation

- Memory usage.
- Rendering performance.
- Audio performance.
- File operations.
- UI responsiveness.
- Resource lifecycle.

PHASE 15 — Quality assurance

- Automated testing.
- Regression testing.
- Code review.
- Edge cases.
- Compatibility.
- Remaining in-game verification.

PHASE 16 — Release preparation

- Documentation.
- README.
- Third-party notices.
- Changelog.
- Version consistency.
- Final verification.
- Final implementation report.

Integrate and test each feature during its own phase. Phase 13 should provide final cross-feature integration and consistency.

Do not postpone all interface development or testing until the final phases.

---

# 21. PERSISTENT PROGRESS AND SESSION RECOVERY

This is a large update which may require multiple Codex sessions.

Maintain TODO.md as a reliable record of the actual implementation state.

At the end of each phase, record:

- Completed functionality.
- Modified files.
- Newly introduced classes.
- Architectural decisions.
- Tests implemented.
- Latest build results.
- Remaining tasks.
- Known issues.
- In-game checks that remain.
- Next recommended development task.

Keep a dedicated continuation section at the top of TODO.md containing:

- Current phase.
- Current task.
- Last completed task.
- Next task.
- Latest successful build.
- Latest test results.
- Active blockers.
- Relevant files for resuming work.

When approaching a session or context limit:

1. Finish the current coherent unit of work where possible.
2. Preserve implemented changes.
3. Update the checklist.
4. Record any incomplete implementation details.
5. Record the exact next action.
6. Leave sufficient information for a fresh session to continue.

If automatic context compaction occurs, continue using the repository documentation and persistent checklist.

Do not interpret context compaction as a reason to stop development.

Do not repeatedly spend time investigating architecture that has already been understood and documented unless new evidence requires it.

---

# 22. FINAL QUALITY REVIEW

Before declaring the update complete, perform an independent review of all implemented functionality.

Inspect every requirement in CREATOR_UPDATE.md and TODO.md.

Verify:

- Every requested feature has been addressed.
- Every interface control is connected to working functionality.
- Every button performs its intended action.
- Every configuration value is correctly applied.
- Every persistent setting is correctly saved.
- Every temporary setting is correctly restored.
- Every new resource has appropriate cleanup.
- Every relevant subsystem handles failure conditions.
- Every existing compatible file format remains supported.
- Every new feature follows Zetori's design language.
- Every expensive feature can be disabled.
- Every major feature has appropriate tests.

Review the complete change set for:

- Regressions.
- Duplicated logic.
- Unnecessary complexity.
- Memory leaks.
- Thread-safety problems.
- Unnecessary allocations.
- Incorrect replay timing.
- Audio desynchronisation.
- Camera inconsistencies.
- UI inconsistencies.
- Incorrect file management.
- Missing error handling.
- Unimplemented requirements.

Fix discovered issues before declaring completion.

Remove temporary development code, unused imports, dead code, unused dependencies and obsolete implementations.

Do not remove existing functionality solely because it complicates the update.

---

# 23. RELEASE PREPARATION

Once implementation is complete:

- Update the README.
- Update relevant feature documentation.
- Document the new camera editor.
- Document the replay library.
- Document OBS setup.
- Document video rendering.
- Document encoder requirements.
- Document configuration changes.
- Document backwards compatibility.
- Update third-party notices where required.
- Prepare a detailed changelog.
- Update the project version consistently to 2.1.0 according to repository conventions.
- Verify the final Release build.
- Verify the final test suite.
- Verify release packaging.

Do not publish a release, upload binaries, deploy external services or push changes to the main branch unless explicitly authorised.

Keep all implementation work available for review.

---

# 24. FINAL DELIVERABLES

Provide a final report containing:

1. Summary of the Creator Update.
2. Completed features.
3. Architectural changes.
4. Important files added and modified.
5. New external dependencies.
6. Build results.
7. Automated test results.
8. Performance considerations.
9. Backwards compatibility results.
10. Configuration changes.
11. Known limitations.
12. Remaining manual verification.
13. A complete in-game testing checklist.
14. Any genuinely incomplete requirements.
15. Instructions for building and testing the updated plugin.

Do not describe the release as production-ready if essential runtime verification remains outstanding.

---

# 25. NON-NEGOTIABLE QUALITY STANDARDS

- No placeholder implementations.
- No fake functionality.
- No hardcoded demonstration data.
- No non-functional interface controls.
- No empty methods presented as completed features.
- No unfinished implementations disguised as working systems.
- No arbitrary removal of difficult requirements.
- No unnecessary redesign of unrelated features.
- No silent degradation of existing functionality.
- No unnecessary dependencies.
- No fabricated test results.
- No excessive comments or whitespace.
- No abandoning implementation after planning.
- No stopping after creating scaffolding.
- No stopping after completing the first phase.

Prioritise:

1. Correctness.
2. Reliability.
3. User experience.
4. Performance.
5. Maintainability.
6. Visual consistency.

Where a requested technical implementation is unsuitable, investigate alternative solutions that achieve the same user-facing outcome.

Use independent engineering judgement.

If a genuine blocker prevents one feature, accurately document it, complete all independent work and return to the blocked feature when possible.

Do not reduce the scope of this update simply because it is large.

Do not ask me to choose routine implementation details that can reasonably be resolved by investigating the existing repository.

Do not repeatedly ask whether to continue.

The final result should feel like a cohesive, professionally engineered major release of Zetori.

Begin by saving this specification, investigating the repository, creating the implementation plan and establishing the persistent development checklist.

Then immediately begin implementing the complete Creator Update.
