# App desktop UI

## Intent

A second desktop UI that works like a desktop app: the logo and "Zetori" at the top left, sections down the left, and the rest of
the window filled with the chosen section. Glossy and professional, and still customisable. The existing UI stays as it is.

## Goals

- Two desktop UIs, **Panels** and **App**, with a switch in Interface, in the App panel and in the app's sidebar.
- Every panel is available in the App without a second copy of its content.
- Its own look, not the Panels styles, with its own settings panel.
- Search, dialogs, tips, notifications and the timeline match the UI in use.

## Not doing

- No change to how Panels looks or behaves, apart from the switch in Interface. Panels stays the default.
- No change to the headset.

## Approaches

1. A new set of controls for the App. Free to look like anything, but it copies every control, menu, dialog and the keyboard navigation.
2. The existing window framework with a second drawing style and a window that draws several panels. Chosen: one set of content and
   controls, and little new code.
3. Panels docked as tabs of one large window. Least code, but it shows one narrow panel in a wide window.

## Behaviour

- The sidebar lists every section and its panels. A section shows its panels as cards in as many columns as fit. A panel scrolls to its card.
- The wardrobe fills the page. Leaving it goes back to the page before.
- The window moves by its title bar, resizes from its edges and maximises. Its place, size and last page are saved.
- Settings: palette, accent, gloss, opacity, glass, page view, columns, sidebar, size, text size, corners, dimming, compact rows and animations.

## Needs testing in the game

The replay timeline, a room with players, AutoRef in a private room, and the frame rate with Glass on.
