# App desktop UI

## Intent

A second desktop UI that works like a desktop app: the logo and "Zetori" at the top left, places down the left, and the rest of
the window filled with a page made for that place. Glossy and professional, and still customisable. The existing UI stays as it is.

A first version put the existing panels as cards in one large window. It was rejected: it has to feel like an app, not panels in a box.

## Goals

- Two desktop UIs, **Panels** and **App**, with a switch in Interface and in the App's General settings.
- Pages laid out for their job, with no panels, cards of panels or collapsible title bars.
- Every setting of the panels is still reachable, by page, tab or search.
- Its own look with its own settings. Search, dialogs, tips, notifications and the timeline match the UI in use.

## Not doing

- No change to how Panels looks or behaves, apart from the switch in Interface. Panels stays the default.
- No change to the headset.

## Approaches

1. Panels as cards in one window. Built first and rejected.
2. A separate set of controls and content for the App. It would copy every setting, menu, dialog and the keyboard navigation.
3. Pages of its own on the existing window framework, with the panels' content drawn as settings rows where a page needs detailed
   settings. Chosen, after a clickable mockup was approved.

## Behaviour

- Places: Home, Players, Camera, Looks, Overlays, Replays, Match, Sound, Wardrobe and Settings. Tabs hold what a page does not show first.
- Players has what the headset tablet shows: the player moving in 3D, frame rate, ping, speed, voice, distance, time in the room, cosmetics,
  signals and actions. Home has everyone in the room and the teleports. Sound has the live microphone.
- The top of Home is a slow cinematic shot of the map you are in, live, from angles found in the map itself. Effects plays each group
  of effects live beside its settings.
- A bar along the bottom always shows the watched player, camera mode, recording, microphone, players and frame rate.
- Overlays shows the live screen. Overlays are dragged, resized and reset on it.
- The window moves by its title bar, resizes from its edges and maximises. Its place, size and last page are saved. A narrow window
  shows the sidebar as icons.
- Changing place, tab or choice always moves: the marker stretches to the new choice and the page fades and slides.
- Search is part of the window: the field in the title bar turns the page into results.
- Recording and OBS are under Replays. Settings that do nothing in the App are left out of it. A page that would be nearly empty is
  joined with another.
- Out of the box: Graphite surface, Silver accent, gloss 100%, opacity 40%. Opacity goes down to 15%.
- Settings: surface, accent, gloss, opacity, glass, sidebar, size, text size, corners, dimming, compact rows and animations.

## Needs testing in the game

The replay timeline, a room with players, AutoRef in a private room, dragging overlays on the live screen, and the frame rate with Glass on.
