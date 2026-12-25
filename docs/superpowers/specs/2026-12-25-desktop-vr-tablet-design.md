# VR tablet on desktop

## Intent

Let desktop users use the VR tablet (not the camera tablet) as a normal feature, over whatever camera they are using.

## Goals

- One key (the existing VR Preview Tablet Key, F9) opens and closes the tablet over the current camera.
- The camera mode and its controls do not change.
- The tablet stays at the same place on screen while the camera moves.
- The mouse clicks to press, drags a side handle to move it and scrolls to bring it nearer or further.
- Side panels, figures and previews work as they do in VR Preview.
- Viewers see the tablet: it is part of the game picture.

## Not doing

- No monitor-only overlay.
- No change to the headset, to the camera tablet or to VR Preview on F8.
- No new saved settings.

## Approaches

1. Surface VR Preview under a new name. Small, but still forces the first-person camera.
2. A desktop tablet over the current camera. Chosen: it keeps the camera.
3. A monitor-only overlay. Hidden from the stream, but far more work and unproven. Rejected.

## Behaviour

- F9 with VR Preview off opens the desktop tablet. F9 again closes it.
- F9 with VR Preview on behaves as today.
- F8 while the desktop tablet is open switches to VR Preview. Putting a headset on closes the desktop tablet.
- A click on the tablet does not also reach the game (Mouse Click). Holding right mouse rests the hand so Freecam look works.
- The panel buttons and hints describe F9 as opening the tablet, outside the VR Preview fold.

## Builder's calls

- How the tablet follows the camera. It must be placed after the camera has moved each frame.
- How close and how small it is drawn so that walls rarely cut through it.
- Hiding the replay hands and wireframe, which belong to the gorilla, in this mode.
- What the camera side panel shows, so it does not picture itself.

## Needs testing in Unity

Every camera mode, replays, moving cameras (no jitter), walls close to the camera, field of view extremes and click-through in camera web editing.
