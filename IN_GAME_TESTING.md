# Creator Update: in-game testing

Nothing here has been run in game. Tick each line on both desktop and headset where it applies, and keep
`BepInEx\LogOutput.log` when something fails.

## Start-up and panels

- [ ] The game starts with no Zetori errors in the log
- [ ] Framing, Replay Library, Export Video, Mixer and OBS panels open, on desktop and in the headset
- [ ] Panels fit at 720p, 1080p and 4K, and search finds their settings
- [ ] With every new feature off, frame times match 2.0.8

## Camera

- [ ] Each transition style between players, modes, web spots and saved positions
- [ ] Switching again mid-transition does not snap or drift; the headset view never moves
- [ ] Avoid Walls pulls the orbit camera in and releases it
- [ ] Every frame shape, offsets, scale, guides, safe zones and follow player
- [ ] Letterbox animates, and turning everything off restores the original picture

## Camera path editor

- [ ] Add, drag, retime, copy, paste, undo and redo keyframes
- [ ] Fly each movement type; constant speed and loop segments
- [ ] Path lines in the world, and no path lines in thumbnails or videos
- [ ] An older `.gcpath` loads and is unchanged afterwards

## Replay library

- [ ] Hundreds of replays: opening the panel does not stall
- [ ] A new recording gets a thumbnail without moving your camera
- [ ] Click plays, Ctrl and Shift select, right-click opens the menu
- [ ] Rename, duplicate, export and delete keep paths, mix, notes and thumbnail together

## Mixer and ducking

- [ ] Level, mute and solo per player through seek, pause, speed and loop
- [ ] The mix comes back when the replay is opened again
- [ ] Ducking lowers soundboard and replay audio while you talk and restores it
- [ ] Unplugging the microphone restores levels

## Export

- [ ] Without FFmpeg, opening Export Video, previewing, adding a job and rendering PNGs skip the download
- [ ] First MP4 via Render Now or Start Queue shows download progress and renders without further input
- [ ] Cancel during download, retry after a network failure, then render again offline using the cache
- [ ] Check FFmpeg lists working encoders and a compatible custom path avoids downloading
- [ ] Preview This Moment matches the finished video
- [ ] Each camera source; a missing web or path is refused with a reason
- [ ] 1080p60 H.264 with voices and sound effects: length, A/V sync, right way up, correct colours
- [ ] 4K, portrait, H.265, hardware encoder, transparent PNG sequence, motion blur
- [ ] HUD, nametags, minimap, scoreboard, kill feed, letterbox and ZFX appear only when selected
- [ ] ZFX looks the same as in the game, with overlays on and off, and the HUD is not stretched in portrait
- [ ] Voices and hand taps move left and right and fade with distance as the camera and players move
- [ ] Watching the same replay, voices and hand taps sound like the exported video
- [ ] Pause, cancel and quit mid-render leave no FFmpeg process and no partial files
- [ ] Afterwards camera, replay position, speed, audio, ZFX, HUD and frame rate are as before
- [ ] An existing file is replaced only after confirming

## OBS (needs OBS Studio)

- [ ] Connect, wrong password, OBS closed, OBS closed mid-session, reconnect
- [ ] Record, pause, stop, replay buffer and save, scene and transition changes
- [ ] Stream start and stop both ask first (use a test stream key)
- [ ] Automation does only what is set, once per event
- [ ] No password in the config, presets or log
