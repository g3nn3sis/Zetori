# HUD Styles Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build every canvas HUD overlay in C# in two switchable styles, Classic (today's look) and Broadcast (new), and delete the Unity asset bundle.

**Architecture:** `HudOverlay` creates its own canvas and asks the overlay to build a view for the current `HudStyle` and `HudFlow` (corner-derived fade and mirroring); it rebuilds when either changes. Each overlay keeps its data logic and talks to an abstract view (`LeaderboardView`, `ScoreboardView`, `Pill`) with a Classic and a Broadcast implementation. Broadcast uses two small custom `Graphic`s (`FadeBand`, `Slash`); Classic uses a code-generated rounded sliced sprite.

**Tech Stack:** C# net48, BepInEx, Unity uGUI + TextMeshPro, xunit for pure logic.

**Spec:** `docs/superpowers/specs/2026-12-08-hud-styles-design.md` (read it; appendix A holds every Classic value).

## Global Constraints

- Build after every task: `dotnet build Zetori.csproj -c Release` must succeed with **0 warnings** (warnings are errors). Never pass `-p:UploadRemoteAssets=false`.
- Pure tests: `dotnet test Tests/Zetori.Tests -c Release` must pass.
- Every new `.cs` file starts with the three-line license header copied from an existing file; no other comments.
- One top-level type per file; block-scoped namespace mirrors the folder; `internal sealed` by default; nullable on.
- Four-space indent, braces on own lines, one blank line between members, one newline at end of file.
- Never rename an existing config section/key. New keys: section `Leaderboard`, `Scoreboard`, `ClosestLava`, `KillFeed`, `Cheat Alerts`, each key `Style`, default `HudStyle.Broadcast`.
- Panel draw code only through `IPanelSurface`; every setting control followed by `panel.Hint(entry)`.
- Log through `Log`; per-frame failures through `Log.*Once`; never an empty `catch`.
- Outside `Zetori.UI`, write `UI.ColorSpace` (not relevant unless touched).
- Commit directly on `master`, message ending with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Broadcast colours: band `(0.04, 0.04, 0.05)` alpha 0.8 (spectated 0.95); accent `(1, 0.55, 0.15)`; tagged `(1, 0.33, 0.05)`; dim text white alpha 0.6; untagged slash white alpha 0.35; cheat amber `(0.95, 0.75, 0.2)`. Classic box colour `(0.05, 0.05, 0.06, 0.74)`.

## Review Focus

1. **Switching style while the overlay is on screen** must rebuild cleanly: no `MissingReferenceException` from rows, caches or pills that pointed into the destroyed canvas. Owned by Task 7 (every `Build` first drops all references to the previous view; every view-side cache lives in the view).
2. **Moving an overlay between corners** in Broadcast must re-mirror it, but moving between two right corners must not rebuild. Pinned by the `HudFlow` equality tests in Task 1.
3. **Changing the HUD font** while Broadcast is shown must keep bold italic. Owned by Task 7: `HudFonts.ApplyFont` assigns `font` only, never `fontStyle`.
4. **Leaderboard with one row, ten rows (key label empty), long names**: all rows stay one shared width and FPS stays in a column. Owned by Task 5 (fixed preferred widths for number and FPS, flexible name).
5. **Dragging in the HUD editor while a rebuild happens** must not throw. `HudEditor.Drag` only writes the placement's config entries, which are the same entries after a rebuild; no editor change is needed. Owned by Task 7 (do not change `HudEditor`; confirm by reading `Drag`).

---

### Task 1: Style and flow logic (pure, tested)

**Files:**
- Create: `Hud/HudStyle.cs`, `Hud/HudStyles.cs`, `Hud/BandFade.cs`, `Hud/HudFlow.cs`
- Modify: `Tests/Zetori.Tests/Zetori.Tests.csproj` (add `<Compile Include>` for `Hud\HudPosition.cs`, `Hud\HudStyle.cs`, `Hud\HudStyles.cs`, `Hud\BandFade.cs`, `Hud\HudFlow.cs`)
- Test: `Tests/Zetori.Tests/HudFlowTests.cs`, `Tests/Zetori.Tests/HudStylesTests.cs`

**Interfaces:**
- Produces:
  - `internal enum HudStyle { Classic, Broadcast }` (no `Count` member: BepInEx lists enum values as choices)
  - `internal static class HudStyles { internal static HudStyle Next(HudStyle style, int step); internal static string Name(HudStyle style); }` — `Next` wraps in both directions over `Enum.GetValues(typeof(HudStyle))`; `Name` returns `style.ToString()`.
  - `internal enum BandFade { TowardRight, TowardLeft, OutBothWays }`
  - `internal readonly struct HudFlow : IEquatable<HudFlow> { internal BandFade Fade { get; } internal bool Mirrored { get; } internal static HudFlow Centered { get; } internal static HudFlow For(HudPosition position); }` plus `Equals(object)`, `GetHashCode`, `==`, `!=`.

- [ ] **Step 1: Write the failing tests**

```csharp
// HudFlowTests
[Fact] public void BottomLeftFadesRightUnmirrored() { var f = HudFlow.For(HudPosition.BottomLeft); Assert.Equal(BandFade.TowardRight, f.Fade); Assert.False(f.Mirrored); }
[Fact] public void BottomRightFadesLeftMirrored() { var f = HudFlow.For(HudPosition.BottomRight); Assert.Equal(BandFade.TowardLeft, f.Fade); Assert.True(f.Mirrored); }
[Fact] public void TopRightFadesLeftMirrored() { var f = HudFlow.For(HudPosition.TopRight); Assert.Equal(BandFade.TowardLeft, f.Fade); Assert.True(f.Mirrored); }
[Fact] public void TopCenterFadesBothWaysUnmirrored() { var f = HudFlow.For(HudPosition.TopCenter); Assert.Equal(BandFade.OutBothWays, f.Fade); Assert.False(f.Mirrored); }
[Fact] public void CenteredEqualsTopCenter() => Assert.True(HudFlow.Centered == HudFlow.For(HudPosition.TopCenter));
[Fact] public void BothRightCornersAreTheSameFlow() => Assert.Equal(HudFlow.For(HudPosition.BottomRight), HudFlow.For(HudPosition.TopRight));
[Fact] public void LeftAndRightCornersDiffer() => Assert.True(HudFlow.For(HudPosition.BottomLeft) != HudFlow.For(HudPosition.BottomRight));

// HudStylesTests
[Fact] public void NextAdvances() => Assert.Equal(HudStyle.Broadcast, HudStyles.Next(HudStyle.Classic, 1));
[Fact] public void NextWrapsForward() => Assert.Equal(HudStyle.Classic, HudStyles.Next(HudStyle.Broadcast, 1));
[Fact] public void NextWrapsBackward() => Assert.Equal(HudStyle.Broadcast, HudStyles.Next(HudStyle.Classic, -1));
[Fact] public void NameIsEnumName() => Assert.Equal("Broadcast", HudStyles.Name(HudStyle.Broadcast));
```

Files use the license header, `using Xunit; using Zetori.Hud;`, namespace `Zetori.Tests`, `public sealed class`.

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test Tests/Zetori.Tests -c Release`
Expected: build failure, `HudFlow` / `HudStyles` not found.

- [ ] **Step 3: Implement the four types in `Hud/`** (namespace `Zetori.Hud`). `HudFlow` has a private constructor `(BandFade fade, bool mirrored)`; `For` switches on the position as the tests state.

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test Tests/Zetori.Tests -c Release` → all pass. Then `dotnet build Zetori.csproj -c Release` → 0 warnings.

- [ ] **Step 5: Commit** — `Add HUD style and flow logic`

---

### Task 2: Style settings and the panel picker

**Files:**
- Modify: `Base/Config/CasterConfig.cs` (fields near the other HUD fields; binds next to each section's existing binds)
- Create: `UI/Panels/StylePicker.cs`
- Modify: `UI/Panels/OverlayPanels.cs`, `UI/Panels/CheatAlertsPanel.cs`, `UI/PanelSettings.cs`

**Interfaces:**
- Consumes: `HudStyle`, `HudStyles` (Task 1).
- Produces: `internal static ConfigEntry<HudStyle> LeaderboardStyle, ScoreboardStyle, ClosestLavaStyle, KillFeedStyle, CheatAlertsStyle` on `CasterConfig`; `internal static class StylePicker { internal static void Draw(IPanelSurface panel, ConfigEntry<HudStyle> entry); }`.

- [ ] **Step 1: Bind the five entries** with `config.Bind(<section>, "Style", HudStyle.Broadcast, "<description>")`. Descriptions, one per entry, in the file's voice, e.g. `"Look of the leaderboard: Classic rounded boxes or Broadcast fading bands with slanted accents."`.

- [ ] **Step 2: Implement `StylePicker.Draw`** modelled on `FontPicker.Draw`: `panel.Label($"Style: {HudStyles.Name(entry.Value)}")`, then a `HorizontalArea` with buttons `"Previous Style"` and `"Next Style"` that set `entry.Value = HudStyles.Next(entry.Value, ∓1)`, each followed by `panel.Hint(entry)`.

- [ ] **Step 3: Wire the picker**: in `OverlayPanels.DrawLeaderboard`, `DrawScoreboard`, `DrawClosestLava`, `DrawKillFeed` right after the enable toggle's `Hint`; in `CheatAlertsPanel.Draw` right after the "On Screen" `Hint`. Add each entry to its panel's `PanelSettings.For` array, right after the enabled entry (Cheat Alerts: after `CheatAlertsOnScreen`).

- [ ] **Step 4: Verify** — `dotnet build Zetori.csproj -c Release` → 0 warnings.

- [ ] **Step 5: Commit** — `Add a Style setting to each HUD panel`

---

### Task 3: Building blocks

**Files:**
- Create: `Shared/Assets/RoundedSprite.cs`
- Modify: `Notifications/NotificationStyle.cs` (`CreateSprite` delegates to `RoundedSprite.Create`; behaviour identical)
- Create: `Hud/HudColors.cs`, `Hud/HudCanvas.cs`, `Hud/HudBuild.cs`
- Create: `Hud/Styles/ClassicBox.cs`, `Hud/Styles/FadeBand.cs`, `Hud/Styles/Slash.cs` (namespace `Zetori.Hud.Styles`)

**Interfaces:**
- Produces:
  - `RoundedSprite.Create(int size, int cornerRadius, int sliceBorder, float pixelsPerUnit) -> Sprite` — `UI.Textures.CreateTexture(size, size, white, white, 0, cornerRadius)`, `HideAndDontSave` on texture and sprite, `SpriteMeshType.FullRect`, borders `sliceBorder` on all sides. NotificationStyle calls `Create(48, cornerRadius, 16, 2400f)`.
  - `HudColors` static readonly `Color`s: `Box, Accent, Tagged, Dim, Band, UntaggedSlash, CheatAmber, FpsGood (0.3,0.9,0.3), FpsWarn (0.95,0.85,0.3), FpsBad (0.95,0.3,0.3)`, `TaggedHex` (string), and `static Color Fps(int fps)` (moved from `Leaderboard.FpsColor`, same thresholds via `FrameRateThresholds`).
  - `HudCanvas.Create(string name, int sortingOrder) -> RectTransform` — new GameObject with `Canvas` (ScreenSpaceOverlay, pixelPerfect false, `sortingOrder`), `CanvasScaler` (ScaleWithScreenSize, 1920×1080, MatchWidthOrHeight, match 0.5, referencePixelsPerUnit 100), `DontDestroyOnLoad`.
  - `HudBuild` static helpers (bodies are the builder's):
    - `RectTransform Child(Transform parent, string name)`
    - `TextMeshProUGUI Text(Transform parent, string name, float size, Color color, TextAlignmentOptions alignment, FontStyles style)` — no wrap, overflow `Overflow`, rich text on, raycastTarget false
    - `LayoutElement Size(GameObject target, float minWidth, float minHeight, float preferredWidth, float preferredHeight, float flexibleWidth = -1f)`
    - `HorizontalLayoutGroup Row(GameObject target, RectOffset padding, float spacing, TextAnchor alignment, bool expandWidth)` and `VerticalLayoutGroup Column(GameObject target, RectOffset padding, float spacing, TextAnchor alignment, bool expandWidth)` — both control child width and height, never expand height
    - `ContentSizeFitter Fit(GameObject target, bool width, bool height)` — preferred size on the chosen axes
    - `RectTransform Overlay(Transform parent, string name, float left, float right)` — a child that ignores layout and stretches over its parent, extended `left`/`right` pixels outward (used for bands and strips)
  - `ClassicBox.Add(GameObject target) -> Image` — sliced `Image`, colour `HudColors.Box`, sprite `RoundedSprite.Create(96, 16, 16, 100f)` cached in a static field.
  - `FadeBand : MaskableGraphic` — `BandFade Fade { get; set; }`, `float FadeLength { get; set; }` (setters call `SetVerticesDirty`); `OnPopulateMesh` draws a solid quad over the rect minus `FadeLength` on each fading side and, on each fading side, a quad whose outer vertices have alpha 0. `raycastTarget` false.
  - `Slash : MaskableGraphic` — `float Skew { get; set; }`; `OnPopulateMesh` draws one quad: bottom-left `(xMin, yMin)`, bottom-right `(xMax - Skew, yMin)`, top-right `(xMax, yMax)`, top-left `(xMin + Skew, yMax)`. Default `Skew` 6. `raycastTarget` false.

- [ ] **Step 1: Extract `RoundedSprite`** and point `NotificationStyle.CreateSprite` at it.
- [ ] **Step 2: Add `HudColors`, `HudCanvas`, `HudBuild`.** `Leaderboard` and `KillFeed` keep their own constants until Task 7.
- [ ] **Step 3: Add `ClassicBox`, `FadeBand`, `Slash`.**
- [ ] **Step 4: Verify** — Release build, 0 warnings.
- [ ] **Step 5: Commit** — `Add HUD building blocks: canvas, layout helpers, rounded box, fade band and slash`

---

### Task 4: Pill views (Closest Lava, Kill Feed, Cheat Alerts)

**Files:**
- Create: `Hud/Styles/PillKind.cs`, `Hud/Styles/Pill.cs`, `Hud/Styles/ClassicPill.cs`, `Hud/Styles/BroadcastPill.cs`

**Interfaces:**
- Consumes: Task 1 and Task 3 types.
- Produces:
  - `internal enum PillKind { ClosestLava, KillFeed, CheatAlert }`
  - `internal abstract class Pill` with `internal RectTransform Root { get; }`, `internal CanvasGroup Group { get; }` (added to the root on creation), `internal abstract float Height { get; }`, `internal abstract void Show(string value)` (no-op when `value` equals the last shown), `internal void SetActive(bool active)` (only when it differs), and `internal static Pill Create(HudStyle style, PillKind kind, Transform parent, HudFlow flow)`.

- [ ] **Step 1: `ClassicPill`** — exact appendix A "Closest Lava pill": root box, `Row(padding 18/18/7/7, spacing 0, MiddleCenter, expandWidth false)`, `Fit(true, true)`, root size (220, 44); child `Value` text 20 pt, `LayoutElement` min/preferred height 26. `Height` 44. Per kind:
  - ClosestLava: base colour `HudColors.Accent`, centred, initial text `"CLOSEST LAVA  <color=#FFFFFF>0.0m</color>"`, `Show(v)` → `$"CLOSEST LAVA  <color=#FFFFFF>{v}</color>"`.
  - KillFeed: base white, alignment `MidlineRight` when `flow.Mirrored` else `MidlineLeft`, `Show(v)` → `$"<color=#{HudColors.TaggedHex}>{v}</color>  TAGGED"`.
  - CheatAlert: base white, `Midline`, `Show(v)` → `v`.
- [ ] **Step 2: `BroadcastPill`** — `Height` 36. Root: `Row(padding 14/14/4/4, spacing 8, MiddleRight when mirrored else MiddleLeft (MiddleCenter for OutBothWays), expandWidth false)`, `Fit(true, true)`, `LayoutElement` preferred height 36. First child: `FadeBand` via `HudBuild.Overlay` extended 48 px on each side `flow.Fade` fades, colour `HudColors.Band`, `FadeLength` 48. Content children are created in reading order with the slash (10 × 24) first, or last when `flow.Mirrored`:
  - ClosestLava: slash `Tagged`; label `"CLOSEST LAVA"` 14 pt `Dim` Italic|Bold; value 22 pt white Bold|Italic, initial `"0.0m"`.
  - KillFeed: slash `Tagged`; value (name) 22 pt white; label `"TAGGED"` 14 pt `Dim` after the name.
  - CheatAlert: slash `CheatAmber`; value 20 pt white; no label.
  `Show(v)` sets only the value text.
- [ ] **Step 3: Verify** — Release build, 0 warnings.
- [ ] **Step 4: Commit** — `Add Classic and Broadcast pill views`

---

### Task 5: Leaderboard views

**Files:**
- Create: `Hud/Overlays/LeaderboardRow.cs`, `Hud/Overlays/LeaderboardView.cs`, `Hud/Overlays/ClassicLeaderboard.cs`, `Hud/Overlays/BroadcastLeaderboard.cs`

**Interfaces:**
- Produces:
  - `internal readonly struct LeaderboardRow` with constructor and get-only properties `string Number, string Name, bool Tagged, bool Selected, bool ShowFps, int Fps, bool ShowIcon, Sprite? Icon`.
  - `internal abstract class LeaderboardView { internal abstract RectTransform Root { get; } internal abstract void Set(int index, in LeaderboardRow row); internal abstract void HideFrom(int index); internal static LeaderboardView Create(HudStyle style, RectTransform canvas, HudFlow flow); }`. Rows are built on demand by index; per-row caches (last FPS value, last texts) live in the view.

- [ ] **Step 1: `ClassicLeaderboard`** — appendix A "Leaderboard" exactly: root `Leaderboard` (size 460×100, `Column(padding 0, spacing 6, UpperLeft, expandWidth true)`, `Fit(false, true)`); each row: box, `Row(padding 16/14/6/6, spacing 10, MiddleLeft, expandWidth false)`, `Size(-1, 42, -1, 42)`; `Number` (accent, 20 pt, centre, 28×26), `Name` (white, 22 pt, left, min/pref width 0, height 28, flexible 1), `Fps` (15 pt, right, 68×24), `Platform` (`Image`, preserveAspect, 26×26). `Set` reproduces today's `Leaderboard.Fill`: name colour tagged/white, `FontStyles.Bold` when selected else `Normal`, FPS text `$"{fps} FPS"` and `HudColors.Fps(fps)` only when the value changes, platform image enabled only with an icon.
- [ ] **Step 2: `BroadcastLeaderboard`** — root: `Column(padding 0, spacing 4, UpperRight when mirrored else UpperLeft, expandWidth true)`, `Fit(true, true)`, so every row stretches to the widest row. Each row: `Size(-1, 40, -1, 40)`, `Row(padding outer 16 / inner 12 / 0 / 0, spacing 8, MiddleRight when mirrored else MiddleLeft, expandWidth false)`; first child a `FadeBand` overlay extended 120 px on the fade side (`flow.Fade`, `FadeLength` 120, colour `Band`); second a 3 px accent strip overlay on the outer edge, enabled only when selected. Content children, reversed when `flow.Mirrored`: number (28 pt white Bold|Italic, preferred width 30), slash (10 × 28), name (24 pt white Bold|Italic, flexible width 1), icon (`Image` 22 × 22), FPS (16 pt Italic, preferred width 64, `HudColors.Fps`). Text alignments follow the mirror. `Set`: slash colour `Tagged` when tagged else `UntaggedSlash`; band alpha 0.95 when selected else 0.8; name always white, never bold-toggled.
- [ ] **Step 3: Verify** — Release build, 0 warnings.
- [ ] **Step 4: Commit** — `Add Classic and Broadcast leaderboard views`

---

### Task 6: Scoreboard views

**Files:**
- Create: `Hud/Overlays/ScoreboardState.cs`, `Hud/Overlays/ScoreboardView.cs`, `Hud/Overlays/ClassicScoreboard.cs`, `Hud/Overlays/BroadcastScoreboard.cs`
- Modify: `Hud/Overlays/Scoreboard.cs` (make `FormatTime` and `WholeSeconds` `internal static`; nothing else yet)

**Interfaces:**
- Produces:
  - `internal readonly struct ScoreboardState` with `string TeamA, string TeamB, int ScoreA, int ScoreB, float Seconds`.
  - `internal abstract class ScoreboardView { internal abstract RectTransform Root { get; } internal abstract void Show(in ScoreboardState state); internal static ScoreboardView Create(HudStyle style, RectTransform canvas, HudFlow flow); }`. The view caches every last-shown value and rewrites the timer only when `Scoreboard.WholeSeconds(Seconds)` changes; timer colour `HudColors.Accent` when `Seconds < 0` else white (Classic used `PreRollColor` = the same accent value).

- [ ] **Step 1: `ClassicScoreboard`** — appendix A "Scoreboard" exactly (root `Scoreboard` 520×96, anchor/pivot (0.5,1), position (0,-24), `Row(0, spacing 8, MiddleCenter)`, `Fit(true,true)`; three boxes in order TeamA, Timer, TeamB with their columns, texts, sizes and colours).
- [ ] **Step 2: `BroadcastScoreboard`** — one row, `Size(-1, 48, -1, 48)`, `Row(padding 24/24/0/0, spacing 12, MiddleCenter)`, `Fit(true,true)`; band overlay per `flow.Fade` (`FadeLength` 120). Children in fixed order (never mirrored): team A name (18 pt `Dim` Bold|Italic, min width 120, right-aligned), score A (40 pt white, min width 60), slash (12 × 36, `Accent`), timer (34 pt, min width 110, centred), slash, score B (40 pt, min width 60), team B name (18 pt `Dim`, min width 120, left-aligned). No "TIME" label.
- [ ] **Step 3: Verify** — Release build, 0 warnings.
- [ ] **Step 4: Commit** — `Add Classic and Broadcast scoreboard views`

---

### Task 7: Switch the overlays to views and remove the bundle

**Files:**
- Modify: `Hud/HudOverlay.cs`, `Hud/Overlays/Leaderboard.cs`, `Hud/Overlays/Scoreboard.cs`, `Hud/Overlays/ClosestLava.cs`, `Hud/Overlays/KillFeed.cs`, `Cheats/CheatAlertFeed.cs`
- Rename: `Hud/HudAssets.cs` → `Hud/HudFonts.cs` (class `HudFonts`, keeps only `CurrentFont` and `ApplyFont`); update `Hud/HeadsetText.cs`, `GameCamera/Vr/VrCameraModel.cs`, `UI/InGame/InGameVisuals.cs`
- Delete: `Resources/Bundles/zetori.bundle`; its `<RemoteAsset>` line in `Zetori.csproj`
- Modify: `CLAUDE.md` (lines 62 and 92: drop "HUD asset bundle"; Gotchas: `HudOverlay` members become `Active`, `ShownWhileEditing`, `SortingOrder`, `Style`, `Build`, `Arrange`, `Refresh`, and `Build` sets `Placement`), `CONTRIBUTING.md:34` (drop "HUD bundle")

**Interfaces:**
- Consumes: everything above.
- Produces, on `HudOverlay`: remove `Prefab` and `Bind`; add `protected abstract int SortingOrder { get; }`, `protected abstract ConfigEntry<HudStyle> Style { get; }`, `protected virtual HudFlow Flow => HudFlow.Centered;`, `protected abstract bool Build(RectTransform canvas, HudStyle style, HudFlow flow);`.

- [ ] **Step 1: Rework `HudOverlay`.** `LateUpdate` reads `Style.Value` and `Flow` once; if an instance exists and either differs from what it was built with, tear down (destroy the canvas, `instance = null`, `Placement = null`, `failed = false`, `InvalidateFont()`), then build. `Build()` (private) creates `HudCanvas.Create($"_{PluginInfo.Name} {OverlayName}", SortingOrder)`, calls the overlay's `Build`, on false logs `$"Building the {OverlayName} overlay failed."`, sets `failed`, destroys the canvas. Keep `failed` blocking retries until the style or flow changes. `ApplyFontIfChanged` calls `HudFonts.ApplyFont`.
- [ ] **Step 2: Rename `HudAssets` → `HudFonts`**, delete the bundle members, fix the three callers. `ApplyFont` must not touch `fontStyle`.
- [ ] **Step 3: Migrate `Leaderboard`.** Sorting 5000, `Style => CasterConfig.LeaderboardStyle`, `Flow => HudFlow.For(HudLayout.PositionOf(HudSlot.Leaderboard))`. `Build` creates the view and sets `Placement` on `view.Root` (same name and entries as today). `Fill` builds a `LeaderboardRow` and calls `view.Set`; `Refresh` ends with `view.HideFrom(shown)`. Remove `Row`, `rows`, `GetRow`, `TaggedColor`, FPS colours (now `HudColors`).
- [ ] **Step 4: Migrate `Scoreboard`.** Sorting 5002, `Style => ScoreboardStyle`, `Flow => HudFlow.For(HudLayout.PositionOf(HudSlot.Scoreboard))`. `Refresh` calls `view.Show(new ScoreboardState(...))`; remove the text fields, caches and `PreRollColor`.
- [ ] **Step 5: Migrate `ClosestLava`.** Sorting 5001, `Style => ClosestLavaStyle`, centred flow. `Build` creates `Pill.Create(style, PillKind.ClosestLava, canvas, flow)`, sets its root anchors/pivot (0.5, 0) and anchored position (0, 24) (that is `basePos`), resets `shownTenths = null`, sets `Placement` on the pill root. `ShowDistance` calls `pill.Show(text)` with `"--"` or `$"{distance:0.0}m"`.
- [ ] **Step 6: Migrate `KillFeed`.** Sorting 5001, `Style => KillFeedStyle`, `Flow => HudFlow.For(HudLayout.PositionOf(HudSlot.KillFeed))`. `Build` first clears `rows`, creates the `Feed` container as today, takes `rowHeight` from the first pill's `Height`. Rows are `Pill`s created with `PillKind.KillFeed`; `Align` keeps setting anchors/pivot to the corner; text alignment now comes from the pill. Entries and tag state stay in the overlay. Remove `TaggedColor`/`TaggedHex` (now `HudColors`).
- [ ] **Step 7: Migrate `CheatAlertFeed`.** Sorting 5001, `Style => CasterConfig.CheatAlertsStyle`, centred flow; same pattern as the kill feed with `PillKind.CheatAlert`, anchors/pivot top-centre as today.
- [ ] **Step 8: Remove the bundle**: delete the file and the `<RemoteAsset>` line; `rg -n "zetori.bundle|HudAssets|Prefab =>" --glob '!External/**' --glob '!docs/**'` returns nothing.
- [ ] **Step 9: Update `CLAUDE.md` and `CONTRIBUTING.md`** as listed above.
- [ ] **Step 10: Verify** — `dotnet build Zetori.csproj -c Release` (0 warnings, DLL copied) and `dotnet test Tests/Zetori.Tests -c Release` (pass). Read `HudEditor.Drag`/`BeginDrag` to confirm they only use the placement's config entries (Review Focus 5).
- [ ] **Step 11: Commit** — `Build the HUD in code with Classic and Broadcast styles and drop the asset bundle`

---

### Task 8: Hand over for the in-game check

- [ ] **Step 1:** Give the owner the spec's "In-game checklist" verbatim, plus: switch style while each overlay is visible, and move the Leaderboard and Kill Feed between left and right corners in Broadcast.
