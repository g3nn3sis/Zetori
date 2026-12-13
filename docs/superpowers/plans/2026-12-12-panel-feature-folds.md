# Panel Feature Folds Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Let panel draw code fold a feature's settings under its switch or under a plain header, on the desktop panel, the in-game panel and the search index.

**Architecture:** Three new `IPanelSurface` members (`Fold`, `FoldToggle`, `Indented`) implemented by `Panel`, `InGameSurface` and `SearchSurface`. Open state lives in a pure `PanelFolds` set, one per desktop `Panel` and one in `InGameSurface`, for the session only. Search records which fold each setting sits in, and revealing a result opens that fold.

**Tech Stack:** C# net48, Unity IMGUI, xunit for pure logic.

**Spec:** `docs/superpowers/specs/2026-12-12-panel-feature-folds-design.md`

## Global Constraints

- Build: `dotnet build Zetori.csproj -c Release`, zero warnings (warnings are errors). Tests: `dotnet test Tests/Zetori.Tests -c Release`.
- No explanatory comments; new `.cs` files carry the three-line license header verbatim; `internal sealed` by default; block namespaces mirroring folders.
- Draw code uses only `IPanelSurface`. Every setting control keeps its `panel.Hint(...)` directly after it.
- No config key, `PanelId`, default or setting behaviour changes. Folds start closed and are not saved.
- Folds do not nest: `Indented` content never contains another `Fold`/`FoldToggle`.
- The working tree holds unrelated uncommitted work (including `UI/Panel.cs`, `UI/Panels/SetupPanels.cs`, `CLAUDE.md`). Do not commit, stash, revert or reformat it; committing is decided with the user at the end.

## Review Focus

- A switch inside a fold shifts the desktop `toggleIndex` of later switches when the fold opens: a later switch may animate once from a stale position, but its value must never change.
- Clicking a `FoldToggle` chevron must flip only the fold, never the setting; clicking the rest of the row flips only the setting.
- A search hit inside a closed fold must reveal the panel with that fold open; a hit on the fold header itself must reveal the panel (and open that fold).
- A disabled `FoldToggle` (`interactable: false`) still opens and closes its fold.
- In VR, leaving a page and coming back shows its folds closed; folds of one page never open another page's folds.

---

### Task 1: Fold support on every surface

**Files:**
- Create: `UI/PanelFolds.cs`
- Modify: `UI/IPanelSurface.cs`, `UI/Panel.cs`, `UI/InGame/InGameSurface.cs`, `UI/Search/SearchSurface.cs`, `UI/Search/SearchEntry.cs`, `UI/Search/SearchIndex.cs`, `UI/Search/PanelSearch.cs`, `UI/PanelOrchestrator.cs`, `CLAUDE.md`, `Tests/Zetori.Tests/Zetori.Tests.csproj`
- Test: `Tests/Zetori.Tests/UI/PanelFoldsTests.cs`

**Interfaces:**
- Produces, on `IPanelSurface`:
  - `bool Fold(string title)`: draws a plain fold header row; returns whether it is open.
  - `bool FoldToggle(string label, bool value, out bool open, bool interactable = true)`: draws a switch row with a fold chevron; returns the new value; `open` reports the fold. `interactable` applies to the switch only.
  - `void Indented(Action draw)`: draws a fold's content.
- Usage the later tasks follow:
  ```csharp
  NameTag.platformIndicator = panel.FoldToggle("Platform Indicator", NameTag.platformIndicator, out bool platformOpen);
  panel.Hint(CasterConfig.NameTagPlatform);
  if (platformOpen) panel.Indented(() => RangeSlider.Draw(panel, "Platform Logo Size", CasterConfig.NameTagPlatformLogoSize, "F2", "x"));
  if (panel.Fold("Placement")) panel.Indented(() => DrawPlacement(...));
  ```
- Produces `PanelFolds` (pure, no Unity types): `bool IsOpen(string title)`, `void Flip(string title)`, `void Open(string title)`, `void Clear()`.
- Produces `SearchEntry.Fold` (string, empty when not in a fold) and `PanelOrchestrator.Reveal(PanelId id, string fold)`.

- [ ] **Step 1: Baseline build and tests**

Run the build and tests. Expected: green. If not green before any change, stop and report.

- [ ] **Step 2: Write the failing tests** in `Tests/Zetori.Tests/UI/PanelFoldsTests.cs`, and add `<Compile Include="..\..\UI\PanelFolds.cs" />` to the test csproj

- `NewFoldIsClosed`: `new PanelFolds().IsOpen("Name")` is false.
- `FlipOpensThenCloses`: after `Flip("Name")` IsOpen is true; after a second `Flip` it is false.
- `FoldsAreIndependent`: after `Flip("Name")`, `IsOpen("Logos")` is false.
- `OpenIsIdempotent`: `Open("Name")` twice leaves IsOpen true; a following `Flip` closes it.
- `ClearClosesAll`: after `Flip("Name")`, `Flip("Logos")`, `Clear()`, both are closed.

- [ ] **Step 3: Run the tests; expect a compile failure** (`PanelFolds` missing).

- [ ] **Step 4: Implement `PanelFolds`** in `UI/PanelFolds.cs` (namespace `Zetori.UI`) over a `HashSet<string>` with ordinal comparison. Run the tests: PASS.

- [ ] **Step 5: Add the three members to `IPanelSurface` and implement them in `Panel`**

- `private readonly PanelFolds folds`; `internal void OpenFold(string title) => folds.Open(title)`.
- `Fold`: one row of `ButtonHeight` with the button surface/hover like a switch row; a chevron at the left (pointing right when closed, down when open; reuse the existing arrow/chevron painting used by the header or `PaintCombo`), the title after it in `rowLabelStyle`. A click anywhere flips the fold. Sets `lastControl` to the row so a following `Hint` works.
- `FoldToggle`: a switch row exactly like `DrawSwitch` (same `toggleIndex`, slide and painting), except the leftmost `ChevronAreaWidth` holds the chevron and the label starts after it. A click in the chevron area flips the fold; a click elsewhere flips the value (only when interactable). The chevron stays clickable when `interactable` is false.
- `Indented`: `private const float FoldIndent = 10f`; a horizontal group with a leading space of `FoldIndent` around a vertical group that runs `draw`. While inside, `ContentWidth` (used for wrapped label heights) is reduced by `FoldIndent`.

- [ ] **Step 6: Implement them in `InGameSurface`**

- `private readonly PanelFolds folds`; `ResetInteraction()` also calls `folds.Clear()` (it runs when the page changes).
- `Fold`: one `Button` element, text `$"{title} {(open ? "-" : "+")}"`, `Active = open`; a click flips the fold.
- `FoldToggle`: one row (`BeginRow`/`EndRow`) holding a `Toggle` element (same text and behaviour as `Toggle`, weight 5) and a `Button` element `"Less"`/`"More"` (weight 1, `Active = open`, always interactable). `controlStart` covers both so the following `Hint` reaches both.
- `Indented`: runs `draw`.

- [ ] **Step 7: Implement them in `SearchSurface` and carry the fold to reveal**

- `Fold` and `FoldToggle` call `Record(title/label)` (the entry's `Fold` is the title itself for `Fold`, empty for `FoldToggle`) and report open as true, value unchanged.
- `Indented` sets the current fold to the last header's title while `draw` runs, then clears it; entries recorded meanwhile carry it as `Fold`.
- `SearchEntry` gains `internal string Fold { get; }` (constructor parameter after `help`); update every `new SearchEntry(...)` (`SearchIndex` passes `string.Empty`).
- `PanelSearch` takes `Action<PanelId, string> reveal` and `Choose` passes `results[slot].Fold`.
- `PanelOrchestrator.Reveal(PanelId id, string fold)`: does what `Reveal(PanelId)` does, then, when `fold` is not empty and the id was not redirected to `PanelId.AutoRef`, calls `panels[(int)id].OpenFold(fold)`. `Reveal(PanelId id)` forwards with `string.Empty`. `new PanelSearch(this, Reveal)` binds the two-argument overload.

- [ ] **Step 8: Update `CLAUDE.md`**: in the Gotchas line "there is no switch list and no section headers inside panels", replace that clause with: a feature's fine-tuning sits in a fold under it (`FoldToggle` for a feature with a switch, `Fold` for a plain group, content in `Indented`); folds start closed, last the session, never nest, and the panel's master switch and most-used settings stay outside them. Change nothing else in the file.

- [ ] **Step 9: Build and test**: zero errors, zero warnings, all tests pass.

### Task 2: Fold the nametag and HUD overlay panels

**Files:**
- Modify: `UI/Panels/OverlayPanels.cs`

**Interfaces:**
- Consumes: `Fold`, `FoldToggle`, `Indented` from Task 1.

- [ ] **Step 1: NameTags.** Outside folds: NameTags switch, Size. Folds, in order:
  - `Fold("Name")`: Player Color, font picker, Name Height, Name Text Size.
  - `FoldToggle("Player FPS", ...)`: FPS Offset, FPS Text Size.
  - `FoldToggle("Platform Indicator", ...)`: Platform Logo Size.
  - `FoldToggle("Zetori Users", ...)`: Zetori Logo Size.
  - `Fold("Logos")`: Swap Logo Sides, Logo Gap.
- [ ] **Step 2: Placement fold.** In Leaderboard, Scoreboard, Closest Lava and Kill Feed, wrap the position picker (where present) and the `DrawPlacement` block (scale, offsets, HUD edit) in `Fold("Placement")`. Everything else in Leaderboard, Closest Lava and Kill Feed stays outside.
- [ ] **Step 3: Scoreboard.** Outside: switch, style, league colours, font. Besides Placement: `Fold("Teams")` with both `DrawTeam` calls; `Fold("Timer")` with the timer label, the Start/Switch Half/Reset row and the two key-reference labels.
- [ ] **Step 4: Build**: zero errors, zero warnings. Every `Hint` still directly follows its control.

### Task 3: Fold the other crowded panels

**Files:**
- Modify: any of `UI/Panels/*.cs` other than `OverlayPanels.cs` and `PanelContent.cs` that draws more than about eight controls (start with `CheatAlertsPanel.cs`, `SetupPanels.cs`, `ViewPanels.cs`, `WorldPanels.cs`, `CapturePanel.cs`, `ReplayPanel.cs`, `WebPanel.cs`, `VrCameraPanel.cs`, `TagManagerPanel.cs`). Leave `UI/Panels/AutoRef/` alone.

**Interfaces:**
- Consumes: `Fold`, `FoldToggle`, `Indented` from Task 1.

- [ ] **Step 1: Fold each crowded panel** by the spec's rules: the master switch and the one or two most-used settings stay outside; a feature with its own switch and settings that only matter when it is on becomes a `FoldToggle` over those settings (e.g. Cheat Alerts "On Screen" over style, font, scale, X, Y, the test/reset row and the HUD edit button); other related groups get a short `Fold` name. Status labels and action buttons people press often stay outside. A panel of eight or fewer controls is left as is.
- [ ] **Step 2: Build**: zero errors, zero warnings. Report which panels changed and their fold layout.
