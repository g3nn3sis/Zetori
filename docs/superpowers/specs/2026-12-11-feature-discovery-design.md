# Feature discovery without a tutorial

## Intent

Players don't know many of Zetori's features exist, and a tutorial doesn't fix that because most
people skip it. Zetori should point features out at the moment they would help and show what is
left to explore, without interrupting anyone and without putting anything on a stream.

## Goals

- A player learns about a feature when they are in a situation where it is useful.
- A player can see at a glance which parts of Zetori they have never opened.
- Nothing extra appears on a clean stream: hints show only while the desktop panels are on screen.
- Each hint shows at most once ever, so hints never nag.
- One setting turns all of it off.

## Non-goals

- No change to the Getting Started tour, the headset tip or the What's New prompt.
- No Show Me button in the headset: a headset tip only says where to go.
- No analytics or anything sent off the machine.

## Anti-goals

- A hint that covers what the player is doing, steals keyboard focus, or appears mid-stream.
- A string of hints right after launch.
- A hint about something the player already uses.

## Approaches

1. **Contextual hints plus unexplored markers** (chosen). A small card appears near the bottom of
   the screen when a situation matches a feature the player hasn't used ("You're watching a room
   with 8 players: press 1-9 to jump to one"). It has Show Me, which opens the panel, and Got It.
   A dot on each panel title bar the player has never opened marks what's left to explore.
   Trade-off: each hint needs a trigger written for it, but each one lands at the right time.
2. **Rotating "Did you know" line** in the Zetori panel. Cheap, but it is the same thing every
   player learns to ignore, and it is not tied to what the player is doing.
3. **A feature checklist panel** listing everything with ticks. Thorough, but it is a tutorial by
   another name: the players who skip tutorials skip checklists too.

The user asked for something other than a tutorial, so approach 1 was picked without a round of
questions (the goal was set with instructions not to stop and ask).

## Design

### Unexplored markers

- A panel counts as explored once it has been expanded, by its arrow, by search, by the tour or by
  a hint's Show Me. The Zetori panel starts expanded, so it is explored on first run. The Replay
  panel opening itself when playback starts does not count.
- Desktop: an unexplored panel draws a small accent dot in its title bar, just left of the arrow.
- In-game panel: the home page's panel tiles draw the same dot in a corner. Opening the tile
  explores the panel on both surfaces, and opening it on the desktop clears the tile's dot.
- Existing players are not shown dots on panels they clearly already use: on the first launch with
  this feature, any panel with a setting changed from its default counts as explored.
- Explored panels are saved in `TipsSeen.txt` alongside the other tips state.

### Contextual hints

- A hint has a stable id, its text (built when shown, so key names follow the player's binds), an
  optional panel to open, a condition, and how long the condition must hold before it shows.
- The schedule (pure logic, unit tested):
  - only while hints are allowed: setting on, desktop panels on screen, not in the headset,
    not editing the HUD, the tour not running;
  - nothing in the first 45 seconds after the panels first show;
  - one hint at a time, at least 4 minutes between hints, at most 3 per launch;
  - a hint's condition must hold, while hints are allowed, for its hold time without a break;
  - a hint is saved as seen once the player has had a chance to read it: a button pressed, the
    card timing out, or at least 4 seconds on screen before something else closed it; a hint
    closed sooner (panels hidden, headset on) comes back later;
  - a hint can be retired without showing when the player uses the feature on their own.
- The card sits bottom-centre, above the replay timeline when it is docked at the bottom, in the
  panel style, with the hint text and two buttons: Show Me (only when there is a panel) and Got It.
  It fades out after 20 seconds, and the timer waits while the mouse is over it; a hovered card
  also keeps Auto Hide from hiding the panels. It never takes keyboard focus.

### Setting

`Interface / Feature Hints` (default on), in the Interface panel with hover help: "Point out
features you haven't tried yet: a dot on panels you have never opened, and a short hint when
something would help." It also covers the markers.

## Hint catalogue

Checked in this order; the first one ready shows. "Retire" means the hint is marked seen without
showing because the player found the feature on their own. "Immediate" hints answer something
the player just did, so they skip the startup quiet, the gap and the per-launch cap, and stay
ready only for 30 seconds after it.

| Id | Shows when (held for) | Opens | Retires when |
| --- | --- | --- | --- |
| ClipNeedsInstantReplay (immediate) | Clip key pressed with no recording and Instant Replay off (0 s) | Capture | Instant Replay on |
| SpectateKeys | Spectating in a room of 3+ players (30 s) | Leaderboard | A player picked with the number, next or previous keys |
| FreecamFly | In Freecam on the desktop (6 s) | Freecam | Right mouse held in Freecam |
| Overlays | In a room of 3+ players with every overlay off (90 s) | NameTags | Any overlay on |
| TagManager | Hosting an infection room where Tag Manager works (20 s) | Tag Manager | Tag Manager panel explored |
| WatchClip (immediate) | A clip or recording just saved (2 s) | Replay | A replay played |
| PhotoBackground (immediate) | A photo just taken with the Scene background (2 s) | Capture | Background not Scene |
| Search | 4 panels opened this launch (3 s) | none | Search opened |
| InstantReplay | In a room of 3+ players, Instant Replay off, not recording (300 s) | Capture | Instant Replay on, or ClipNeedsInstantReplay seen |
| EditHud | An overlay on, in a room (60 s) | none | HUD editor used |
| CameraWeb | In Freecam in a room (180 s) | Camera Web | Web camera mode used |
| AutoRef | Scoreboard on, in a room, AutoRef off (120 s) | AutoRef | AutoRef turned on, or its panel explored |
| Presets | A setting changed this launch and no presets saved (300 s) | Presets | A preset exists |
| HidePanels | Panels on screen in a room (600 s) | none | Panels hidden with the menu key |

Hints are not shown while a replay plays, so the card never sits on the replay timeline.

### Headset tips

VR players get their own catalogue, shown as headset-only text a little below eye level (never on
the stream), with its own copy of the same schedule. They show only after the player has opened
the in-game panel once (the headset reminder covers that) and never while the panel is open.

| Id | Shows when (held for) | Retires when |
| --- | --- | --- |
| VrCameraTablet | In the VR camera mode (60 s) | The camera tablet has been out |
| VrMovePanel | The in-game panel opened twice this launch (2 s) | The panel has been gripped |
| VrPlayers | In a room of 3+ players (120 s) | The Players page has been opened |
| VrCameraShots | The tablet has been out, in a room (180 s) | The VR Camera page has been opened |
| VrUnopened | The panel opened and some panel still has a dot (300 s) | 3 panels opened this launch |

### Also

The search box's empty state suggests a few searches ("Try replay, photo, webs or scoreboard"),
so a player who opens it without knowing names still finds something.

## Calls made without asking

- Approach 1, the schedule numbers (45 s, 4 min, 3 per launch, 20 s card) and the catalogue.
- One setting for markers and hints, default on, with a Stop Tips button on the card.
- Separate desktop and headset catalogues sharing one schedule design.

## Left to the builder

Exact dot size and placement, card width and padding, and the wording of each hint within the
rules above.
