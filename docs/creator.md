# Creator tools

Tools for filming, editing and publishing replays. Each has a panel, and every one is off or idle until you use it.

## Camera transitions

Turn on **Transitions** in the **Camera** panel to blend the camera when the view changes: another player,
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

Rendering uses the replay and the game window until it finishes, and can be paused or cancelled. Jobs can be
queued. Videos go to `Videos\Zetori\` unless you choose another folder, and an existing file is replaced only
after you confirm.

### Encoder

MP4 needs [FFmpeg](https://ffmpeg.org/), which Zetori neither includes nor downloads. Put `ffmpeg.exe` in
`Zetori\Encoder\` under the game folder, add it to your `PATH`, or type its full path in the panel, then press
**Check FFmpeg**. Zetori tests which of NVIDIA, AMD, Intel and software encoders work on your computer.
Use a build from a source you trust; its own licence applies. PNG sequences, including transparent ones, need
no encoder.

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
