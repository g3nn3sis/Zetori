# App rework: a control room instead of settings pages

## Why

The App became the default desktop UI, and its layout was not earning its size. The window covers the game being cast, the same players
are listed in four places, and Camera, Players and Overlays are separate pages although a caster uses them together. The user approved
a clickable mockup of the layout below and asked for every page to be built as shown.

## Goals

- Everything needed during a cast is reachable from any page, and the App can fold away so the game is in full view.
- Pages lead with a live picture or the thing they are about. No nearly empty pages, no list shown twice.
- Graphite, Silver, 40% opacity, the moving selection and the motion rules stay.

## Not changing

Panels stays pixel-identical. Settings and Wardrobe keep their content. No setting is removed, renamed or hidden.

## Approaches

1. **Restyle the pages in place.** Quick, but the window still covers the game and the lists still repeat.
2. **A full screen studio around the game.** Striking, but it shrinks the game and is slow for a quick change.
3. **A control room in a window, with a deck on every page.** Chosen: it fixes both problems and keeps what already works.

## Design

- **Default:** `Desktop UI` defaults to App. The App was never released, so people updating from 2.1.0 have no saved choice yet.
- **Deck:** the bottom bar has the live picture, the watched player, every player's face with its number key, camera modes, record and
  microphone, tinted with the watched player's colour. What does not fit is dropped in a fixed order (`DeckLayout`).
- **Folding:** a title bar button shrinks the App to the deck at the bottom of the screen. The deck can be dragged and stays folded
  after a restart. Opening a page from elsewhere, or search, unfolds it.
- **Sidebar:** Home, then Live, Match, Sound, Broadcast, then Looks, Overlays, Wardrobe, then Replays, with what is going on beside each.
- **Live** has Stage (large live picture with overlay switches, angle, saved spots, the watched player), Players (a card each, in their
  colour), Camera, Framing and Movement. It replaces Players and Camera.
- **Home:** the map film, shortcuts to the last replay, look and overlays, joining, teleports and maps.
- **Match:** team tiles in their colours, tagged against running, sides, with AutoRef and tag control beside them.
- **Sound:** adds a fader for each player. **Broadcast:** OBS, moved out of Replays.
- **Looks:** Scene puts look and sky under one live picture with Hold To Compare and the time of day beside it, then Fine Tune and Effects.
- **Overlays:** the one-click HUD looks and a tile for each overlay under the live screen.
- **Replays:** the chosen replay large with its highlights marked, above a grid. Highlight times are saved in the replay's info file
  from now on; older ones get theirs the next time they are played.

Text over the live picture steps aside when an overlay is under it, and while the pointer is on the picture.

## Checks

Unit tests for the page map, the deck's fitting, folding frames and the info file. Every page photographed in the live probe at several
sizes, and Panels compared pixel for pixel with the build before.
