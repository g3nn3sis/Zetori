# Panel feature folds

## Intent

Desktop panels read as one long flat list of controls (the NameTags panel has 20). Users find them
cluttered. A panel should read as a short list of features; the fine-tuning of each feature sits one
click away in a fold under it.

## Goals

- A feature with an on/off switch is one switch row with a chevron; the chevron opens its settings
  below, indented. The switch works without opening the fold.
- Settings with no switch of their own get a plain fold header (`Name`, `Placement`).
- Each panel's master switch and its one or two most-used settings stay outside any fold.
- Folds start closed; open state lasts for the session only (not in config or presets).
- The in-game VR panel shows the same folds as pressable header rows.
- Search indexes settings inside closed folds; revealing a search result opens its fold.

## Non-goals

- No new panels, no change to config keys, `PanelId`s, defaults or behaviour of any setting.
- No change to what a setting does; only where it is drawn.

## Anti-goals

- A setting that becomes unreachable or unsearchable.
- Folds that reset every frame or flicker in VR.

## Approaches

1. **Folds inside panels via `IPanelSurface` (picked).** Two new surface members, a plain fold and a
   switch-with-fold, implemented by the desktop `Panel`, `InGameSurface` and `SearchSurface`. One
   change to draw code reaches desktop, in-game and search.
2. **Split features into their own panels.** Rejected: more panels in an already crowded layout.
3. **One "Advanced" fold per panel.** Rejected: still a long flat list once opened.

## Rollout

NameTags first; then the placement block of Leaderboard, Scoreboard, Kill Feed and Closest Lava; then
any other panel with more than about eight controls (Cheat Alerts, Setup and similar).

## Constraints

- Draw code uses only `IPanelSurface`.
- Every control keeps its `panel.Hint(...)`.
- `CLAUDE.md` "no section headers inside panels" is replaced by a description of folds.

## Left to the builder

Fold names and exactly which settings go in which fold per panel, following the goals above.
