# HUD styles: Classic and Broadcast, built in code

## Intent

The canvas HUD (Leaderboard, Scoreboard, Closest Lava, Kill Feed, Cheat Alerts) is built today
from three prefabs in `Resources/Bundles/zetori.bundle`, exported from a separate Unity project.
The owner does not want to maintain or back up a Unity project only for that bundle. At the
same time they want a new, more broadcast-like look, inspired by another casting mod's
leaderboard, while keeping the current look available.

So: every HUD is built in C# at runtime, in two styles the user switches between per HUD, the
same way fonts are picked for nametags. The bundle and the Unity project go away.

## Goals

- Build all five canvas overlays in code; delete `zetori.bundle`, its `<RemoteAsset>` entry and
  the bundle-loading code. No Unity project is needed for anything HUD-related afterwards.
- **Classic** style: a faithful rebuild of today's prefabs from the exact values read out of the
  bundle (appendix A). An existing user switching to Classic sees what they see today.
- **Broadcast** style: the new look described below.
- One **Style** setting per HUD (five settings), switchable live from that HUD's panel, on both
  the desktop and the in-game panel.

## Non-goals

- No layout data file or style editor. Styles are C# code.
- No change to what each overlay shows, when it shows, its placement, scale, offsets, corner
  positions, the HUD editor, or the shared HUD font setting.
- MiniMap and `HeadsetText` are not canvas-prefab overlays and are untouched.
- No team colours or new scoreboard features.

## Anti-goals

- Copying the reference mod's art, branding, decorations or themed (ocean) scoreboard. Only the
  general idea of its leaderboard row is borrowed: no box, a dark band that fades out, heavy
  italic type, a slanted colour slash.
- Classic drifting visibly from today's look.
- Any desktop-only code in panel draw methods (they must work through `IPanelSurface`).

## Constraints

- The game cannot be run from here; the Release build (warnings as errors) is the only check.
  Behaviour that cannot be verified must be preserved exactly. Classic and Broadcast will be
  checked in game by the owner afterwards (checklist at the end).
- Everything in `CLAUDE.md`: no comments, license header, one type per file, namespaces mirror
  folders, `internal sealed`, config rules, `panel.Hint` after every setting, `PanelSettings.For`.
- Only stock uGUI and TextMeshPro components, which the game already ships: `Canvas`,
  `CanvasScaler`, `Image`, `TextMeshProUGUI`, layout groups, `ContentSizeFitter`,
  `LayoutElement`, `CanvasGroup`, plus small custom `Graphic` subclasses where needed.
- Older Zetori releases still download `zetori.bundle` from R2. Remove it from this repo and build
  only; do not delete it from R2.

## Approaches considered

- **A. Both styles in C#, bundle removed (chosen).** Removes Unity entirely and saves a 650 KB
  launch download. Cost: Classic must be rebuilt by hand from extracted values and checked in game.
- **B. Broadcast in C#, keep the bundle for Classic.** Less work and Classic is guaranteed
  identical, but leaves a frozen binary that can never change without Unity, which is the thing
  the owner wants gone. Rejected.
- **C. Styles described in a layout data file read by one generic builder.** Lets styles change
  without C#, but means maintaining a home-made prefab format for two styles. Rejected as
  overkill.

## Design

### Settings

| Section | Key | Type | Default |
|---|---|---|---|
| `Leaderboard` | `Style` | `HudStyle` | `Broadcast` |
| `Scoreboard` | `Style` | `HudStyle` | `Broadcast` |
| `ClosestLava` | `Style` | `HudStyle` | `Broadcast` |
| `KillFeed` | `Style` | `HudStyle` | `Broadcast` |
| `Cheat Alerts` | `Style` | `HudStyle` | `Broadcast` |

`HudStyle` is an enum `{ Classic, Broadcast }` in `Hud/`. The keys are new, so existing users
also get Broadcast and can switch back. Each entry goes in that panel's `PanelSettings.For` list,
so Reset Panel resets it.

In each panel, a style control sits right after the panel's enable toggle (for Cheat Alerts,
after "On Screen"). It reads `Style: Broadcast` with Previous / Next buttons, like `FontPicker`,
so a third style later costs nothing in the UI. It is a shared `StylePicker` in `UI/Panels/`,
followed by `panel.Hint(entry)`.

### Overlay construction

`HudOverlay` stops taking a prefab. It creates the canvas itself: a screen-space overlay
`Canvas` with a `CanvasScaler` (scale with screen size, 1920×1080 reference, match 0.5,
100 reference pixels per unit) and the same sorting order as today (Leaderboard 5000; Closest
Lava, Kill Feed and Cheat Alerts 5001; Scoreboard 5002). It then asks the overlay to build its
view for the current style.

Each overlay keeps its data logic (what to show, timing, fades, tag detection, replay handling)
and moves its presentation into a view with one implementation per style. The overlay talks
only to the view's abstract surface, for example "set row *i* to number, name, tagged,
selected, fps, platform". It never touches components directly, so the two styles can differ
freely in structure.

When an overlay's Style value changes, `HudOverlay` destroys the canvas and builds it again in
the new style, exactly as on first build. Any per-view cache (rows, last shown text) lives in the
view, so it resets with it. The overlay's own data, such as kill feed entries, survives. Bind
failure handling (`failed`) stays, but there is no longer a "missing bundle" case.

`HudPlacement` targets the view's root rect (or the feed container for Kill Feed and Cheat
Alerts), as today, so the HUD editor keeps working. It measures enabled `Graphic`s, which
includes the new band and slash graphics.

Font: `HudAssets` loses the bundle and keeps only `CurrentFont` / `ApplyFont`, which
`HeadsetText`, `VrCameraModel` and `InGameVisuals` also use. Rename it to `HudFonts`, since it
no longer holds assets. `ApplyFont` changes only the font asset, never `fontStyle`, so
Broadcast's bold-italic styling survives a font change.

### Shared pieces

- **Rounded box (Classic):** a 96×96 white texture with anti-aliased rounded corners
  (radius 16), wrapped as a sprite with a 16 px border on all sides and drawn sliced. This
  matches the bundle's `RoundedBox` sprite (96×96, border 16, 100 ppu). The Image colour
  supplies the tint. `Notifications/NotificationStyle.CreateSprite` already generates a rounded
  sliced sprite, so extract and reuse it (to `Shared/` if both features use it) rather than
  writing a second one.
- **Fade band (Broadcast):** a `Graphic` that fills its rect with a horizontal alpha gradient
  (vertex colours, no texture). Its colour is solid at the "inner" end and transparent at the
  other. It supports fading toward the right, toward the left, or out both ways from the centre.
- **Slash (Broadcast):** a `Graphic` that draws a parallelogram (a quad whose top edge is shifted
  right of the bottom edge) at its rect's size. It is crisp at any scale and needs no texture.
- A small builder helper at `Hud/` root for the repetitive parts (child rect, TMP text with
  no-wrap and overflow, layout element sizes) so views stay short.

### Broadcast look

**Fade direction rule (every Broadcast overlay):** in a corner slot the band is solid on the
outer edge and fades toward the screen centre. In a centred slot (Scoreboard top-centre,
Closest Lava bottom-centre, Cheat Alerts centre) it fades out both ways. Elements that sit on
the "outer edge" (the leaderboard number, the pill slash) mirror with the corner. A Broadcast
view whose overlay changes corner is rebuilt, the same way a style change rebuilds it.

Units are 1080p canvas pixels. All Broadcast text is `Bold | Italic` in the HUD font; the
picker's bundled Anton, Bebas Neue or Oswald give the intended look. Shared colours: band
`(0.04, 0.04, 0.05)` at alpha 0.8; accent orange `(1, 0.55, 0.15)`; tagged / lava red
`(1, 0.33, 0.05)` (today's `TaggedColor`); dim text white at alpha 0.6.

**Leaderboard row** (one per player, 4 px apart, 40 px tall):

```
 ▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▒▒░░
  1 ▰ TIMEO [steam]  90 FPS
```

- All rows share one width, the widest row's content (owner's decision), so the block reads as
  one column with FPS lined up, like Classic. A fade band behind each row is solid behind that
  shared content width and fades over about 120 px past it, toward the screen centre (the
  Leaderboard only has corner slots).
- Elements in order: number (28 pt, white, about 30 px wide), slash (10 × 28, 8 px gaps),
  name (24 pt, white), platform icon (22 px, when enabled), FPS (16 pt, today's green / amber /
  red, when enabled). In a right corner the order is mirrored so the number stays on the outer
  edge.
- Slash colour carries tag state: tagged red when tagged, white at alpha 0.35 when not. The name
  stays white; Classic keeps today's behaviour of colouring the name.
- Spectated player: band alpha 0.95 and a 3 px accent-orange strip on the outer edge of the row.
  This replaces Classic's bold name.

**Scoreboard** (one line, 48 px tall, top-centre by default):

```
 ░▒▒▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▒▒░
   TEAM A   3 ▰  1:24  ▰ 5   TEAM B
```

- One band, fading per the rule above: out both ways at top-centre (the default), toward the
  screen centre in a corner. The element order never mirrors; only the band does.
- Team names 18 pt dim; scores 40 pt white; timer 34 pt white, or accent orange during the
  pre-roll (negative time), as today; slashes (12 × 36) in accent orange between the scores and
  the timer. No "TIME" label.
- Team names and scores keep their current minimum widths so the line does not jump as numbers
  change.

**Pill** (shared by Closest Lava, Kill Feed and Cheat Alerts; 36 px tall):

```
 ░▒▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▒░
   ▰ CLOSEST LAVA  12.3m
```

- A slash on the leading edge, then a small dim label (14 pt) and a large value (22 pt white),
  on a band. The band fades both ways when centred, or toward the screen centre when in a corner.
- Closest Lava: slash lava red, label `CLOSEST LAVA`, value `12.3m` or `--`.
- Kill Feed: slash tagged red, value is the player name, label `TAGGED` placed after the name;
  the name is white, the slash carries the colour. Rows align to their corner as today. The
  slash stays on the outer edge, so in a right corner (the default, TopRight) a row reads
  `NAME  TAGGED ▰`, right-aligned; in BottomLeft it reads `▰ NAME  TAGGED`. The text order
  itself never reverses.
- Cheat Alerts: slash amber `(0.95, 0.75, 0.2)`, single text at 20 pt (the alert text, no
  label), centred.

### Classic look

Rebuild appendix A exactly: same hierarchy shape, sizes, paddings, spacings, alignments,
layout flags, colours, font sizes and texts. The Classic Kill Feed and Cheat Alerts keep doing
what they do now with the Closest Lava pill (white text, their own rich-text colouring, their
own alignment).

### Removal

- Delete `Resources/Bundles/zetori.bundle` and its `<RemoteAsset>` line in `Zetori.csproj`.
- Delete the bundle loading, `Ready`, and the three prefab properties.
- Update `CLAUDE.md` (Layout: "HUD asset bundle" mentions in `Hud/` and `Resources/`; Gotchas:
  the `HudOverlay` member list now reads `Active`, `ShownWhileEditing`, a build method, `Arrange`,
  `Refresh`).

### Builder-check calls (made by the designer, open to the owner's correction)

- A rebuild (style or corner change) clears the overlay's `failed` flag and replaces its
  `Placement`; the HUD editor must cope with a placement being replaced mid-drag by ending the
  drag.
- Presets saved before this change have no `Style` key and load as Broadcast, like any new key.
- Cheat Alert text keeps its own rich-text colouring in both styles.
- Removing the bundle does not affect older releases: each DLL pins its own remote-asset
  manifest.

## Left to the builder

- Exact class and file names, and whether the per-overlay views sit beside their overlay in
  `Hud/Overlays/` (and `Cheats/` for Cheat Alerts) with the shared pieces under a new
  `Hud/Styles/` folder. Follow the folder rules in `CLAUDE.md`, and never name a folder after a
  type inside it.
- The shape of each view's abstract surface.
- Pixel tuning of Broadcast within the spirit above: gaps, fade length, slash skew.
- Whether `Leaderboard` / `KillFeed` colour constants move into a shared place, per the "reuse
  before copying" rule.

## In-game checklist for the owner

1. Each overlay in Broadcast: renders, fonts apply, corner mirroring for Leaderboard and Kill
   Feed, tagged and spectated states on the leaderboard, scoreboard pre-roll colour.
2. Switch each overlay to Classic and compare with a screenshot from the current release.
3. Switch styles while the overlay is visible: it rebuilds without errors in the log.
4. HUD editor: drag and scroll every overlay in both styles; the outline matches what is drawn.
5. 720p and 4K: sizes look right.

## Appendix A: Classic values (read from `zetori.bundle`)

Every canvas: Canvas render mode screen-space overlay, not pixel-perfect; CanvasScaler scale with
screen size, 1920×1080, match width/height 0.5, 100 reference pixels per unit. Box colour
everywhere is `rgba(0.050, 0.050, 0.060, 0.740)` with the rounded box sprite, Image type Sliced,
fill centre. Accent orange is `(1, 0.55, 0.15, 1)`. All TMP text: font style normal, vertical
alignment middle (512), no auto-size, no wrap, rich text on. TMP horizontal alignment values:
1 left, 2 centre, 4 right. Layout child alignment values: 3 middle-left, 4 middle-centre.

**Leaderboard** (sorting order 5000)
- `Leaderboard`: anchor/pivot (0,0), position (24,24), size (460,100). VerticalLayoutGroup:
  padding 0, spacing 6, upper-left, control width + height, force-expand width only.
  ContentSizeFitter: vertical preferred.
- `RowTemplate` (inactive): box. HorizontalLayoutGroup: padding L16 R14 T6 B6, middle-left,
  spacing 10, control width + height, no force-expand. LayoutElement min/preferred height 42.
  - `Number`: text "1", accent orange, 20 pt, centre. LayoutElement min/pref 28 × 26.
  - `Name`: white, 22 pt, left. LayoutElement min/pref width 0, height 28, flexible width 1.
  - `Fps`: "72 FPS", `(0.3, 0.9, 0.3)`, 15 pt, right. LayoutElement min/pref 68 × 24.
  - `Platform`: Image white, no sprite, simple, preserve aspect. LayoutElement min/pref 26 × 26.

**Scoreboard** (sorting order 5002)
- `Scoreboard`: anchor (0.5,1), pivot (0.5,1), position (0,-24), size (520,96).
  HorizontalLayoutGroup: padding 0, middle-centre, spacing 8, control width + height, no
  force-expand. ContentSizeFitter: both preferred.
- `TeamANameBox` / `TeamBNameBox`: box. VerticalLayoutGroup: padding L18 R18 T8 B8,
  middle-centre, spacing 0, control width + height, force-expand width. ContentSizeFitter both
  preferred.
  - `TeamAName` / `TeamBName`: "TEAM A" / "TEAM B", white, 16 pt, centre. LayoutElement min
    120 × 20, preferred 140 × 20.
  - `TeamAScore` / `TeamBScore`: "0", accent orange, 34 pt, centre. LayoutElement min 120 × 38,
    preferred 140 × 38.
- `TimerBox` (between the teams): box. VerticalLayoutGroup: padding L16 R16 T8 B8, otherwise as
  the name boxes. ContentSizeFitter both preferred.
  - `TimerLabel`: "TIME", accent orange, 14 pt, centre. LayoutElement min 96 × 18, preferred
    110 × 18.
  - `TimerText`: "5:00", white, 32 pt, centre. LayoutElement min 96 × 36, preferred 110 × 36.

**Closest Lava pill** (sorting order 5001; also the Kill Feed and Cheat Alerts row template)
- `ClosestLava`: box. Anchor (0.5,0), pivot (0.5,0), position (0,24), size (220,44).
  HorizontalLayoutGroup: padding L18 R18 T7 B7, middle-centre, spacing 0, control width +
  height, no force-expand. ContentSizeFitter both preferred.
  - `Value`: "CLOSEST LAVA  <color=#FFFFFF>0.0m</color>", accent orange, 20 pt, centre,
    overflow mode 0. LayoutElement preferred height 26 (min 26).
