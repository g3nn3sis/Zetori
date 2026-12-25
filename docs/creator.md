# Creator tools

Tools for filming, editing and publishing replays. Each has a panel. Camera transitions are on by default; every
other tool is off or idle until you use it.

## Camera transitions

**Transitions** in the **Camera** panel, on by default, blend the camera when the view changes: another player,
mode, web spot, saved position or keyframe. Styles are Cut, Linear, Ease In, Ease Out, Ease In Out, Smooth and
Fade. **Avoid Walls** pulls an orbiting camera in front of walls. Transitions never move the headset camera.

**Saved Positions** in the Camera panel keeps views you can return to. They are stored in
`Zetori\CameraPositions.txt`.

## Framing and letterboxing

The **Framing** panel frames the picture for 16:9, 9:16, 4:5, 1:1, 21:9, your display or a custom shape, with
offsets, scale, subject following, thirds, centre guides and safe zones for vertical video. **Crop** shows the
frame inside your screen; native aspect changes the projection without stretching. **Letterbox** adds animated
cinematic bars. Guides are never drawn into exported videos, and the headset view is never covered.
Framing, guide and letterbox keys are set in the Keybinds panel.

## Camera path editor

Open **Camera Path** while a replay plays. Add keyframes from the current camera, then set how each segment
moves (linear, smooth, Catmull-Rom, Bezier, hold or cut), its easing, roll, field of view and look-at target.
A replay can hold several named paths. **Timeline Editor** shows the keyframes on a zoomable timeline, and the
path can be drawn in the world.

With the pointer over the timeline:

| Keys | Action |
| --- | --- |
| `Delete` | Delete the selected keyframes |
| `Ctrl` + `A` / `C` / `V` / `D` | Select all / copy / paste / duplicate |
| `Ctrl` + `Z` / `Ctrl` + `Y` | Undo / redo |
| `,` / `.` | Step one frame |
| `Left` / `Right` | Previous / next keyframe |
| `Home` / `End` / `F` | Start / end / show the whole replay |

Paths are saved beside the replay as `.gcpaths`, with a backup of the last version. An older `.gcpath` is read
and left as it was. **Import And Export** copies paths through `Zetori\CameraPaths\`.

## Replay library

The **Replay Library** panel lists saved replays with a thumbnail, length, date, size, map and players. Search,
sort and filter them, mark favourites, and add descriptions and tags. Click to play, `Ctrl`-click to select,
`Shift`-click for a range and right-click for more. Renaming, duplicating and deleting take the camera paths,
mix, notes and thumbnail along. **Export** copies them to `Zetori\Exported Replays\`.

Older replays are read in the background. A replay recorded before this version gets its thumbnail, map,
voice and highlight details after you open it once. Notes are kept in `.gcinfo` files beside each replay and
thumbnails in `Zetori\Thumbnails\`.

## Voice mixer and ducking

The **Mixer** panel gives every recorded player, your recorded microphone and the game sound effects a level,
mute and solo, with meters. The mix is saved per replay as `.gcmix` and can be applied to exports. The
recording itself is never changed. Environmental sound is not part of the replay format, so it has no channel.

**Ducking** lowers soundboard and replay audio while you speak, with threshold, depth, attack, hold and release.
It never changes your Windows or game volume settings, and no microphone audio is stored.

## Export video

The **Export Video** panel renders a replay to a file. Choose the camera (what you see now, a player, first or
third person, a captured position, a camera web or a named path), the range (whole replay, marked range,
highlights or your own times), the size, frame rate, overlays and sound. The panel states exactly what will be
rendered. **Preview This Moment** draws one frame the way the video will show it.

Voices and hand taps are heard from the video's camera: left or right by where each player is, and quieter the
farther away they are. Watching the replay in the game sounds the same way.

Rendering uses the replay and the game window until it finishes, and can be paused or cancelled. Jobs can be
queued. Videos go to `Videos\Zetori\` unless you choose another folder, and an existing file is replaced only
after you confirm.

### Encoder

Press **Render Now** or **Start Queue**. If no compatible FFmpeg is available, the first MP4 render
downloads the [Windows essentials build](https://github.com/GyanD/codexffmpeg/releases/tag/9.1)
(114 MiB) and verifies it before running it locally. Zetori keeps the encoder in
`%LOCALAPPDATA%\Zetori\Encoder\9.1\` for offline use. If the download fails, check your connection
and free disk space, then press **Retry** and **Start Queue**.

Zetori checks a custom path under **Output**, then `Zetori\Encoder\ffmpeg.exe` in the game folder,
then `PATH` before using the automatic copy. **Check FFmpeg** tests local encoders without downloading
anything. Previewing, adding jobs to the queue and exporting PNG sequences need no encoder.

## OBS

The **OBS** panel controls OBS Studio through its built-in WebSocket server: recording, the replay buffer,
streaming, scenes and transitions.

1. In OBS, open **Tools → WebSocket Server Settings**, enable the server and note the port and password.
2. In Zetori, open **OBS → Connection**, save the password, and turn on **Connect to OBS**.

Zetori connects to this computer by default. Another address has to be confirmed first. The password is
encrypted for your Windows account in `Zetori\Obs\Password.bin` and is never written to settings, presets or
logs. Starting and stopping a stream always asks first. **Automation** is off by default, can record, save the
replay buffer or switch scenes when things happen in Zetori, and never starts a stream.

## Settings and compatibility

New settings live in the `Transitions`, `Framing`, `Letterbox`, `Camera Path`, `Replay Library`, `Ducking`,
`Export` and `OBS` sections. No existing section or key was renamed. OBS connection details are kept out of
presets. Existing `.gcreplay`, `.gcpath`, camera web, look and preset files keep working.
