# ZFX Shaders and ZFX Effects Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Rename today's ZFX to ZFX Shaders and add ZFX Effects, which adjusts the game's own effects.

**Architecture:** `EffectController` finds particle systems, trails, campfires and ripples while any group
is adjusted, sorts each into an `EffectGroup`, and hands it the group's `EffectTuning`. Each value goes
through `TunedValue<T>`, which remembers what the game had. Harmony patches catch pooled effects as they
appear and effects whose values the game rewrites while they play.

**Tech Stack:** C# / net48 BepInEx, Harmony, Unity 6000.2.9f1 particle API, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-23-zfx-shaders-and-effects-design.md`

## Global Constraints

- `PanelId.Zfx` and the `ZFX` section keep their names. New section: `ZFX Effects`. New id: `PanelId.ZfxEffects`.
- Ranges: Amount and Brightness 0 to 3, Size and Speed 0.25 to 3. All default to 1.
- Release build with zero warnings, `python Tools/verify.py` green, comment-free C#, no AI attribution.
- No work per frame while every group is plain.

## Review Focus

- The same effect adjusted twice must not compound (Task 2, `TunedValue`).
- The game rewrites a value, then the group is reset: the game's latest value comes back (Task 2).
- `FireworkPrefab`, `FireCrackerFX` and `Firefly` are not Fire, `TrainEngine` is not Weather (Task 2).
- A look saved before this change loads with every effect as the game has it (Task 2).
- An inactive effect whose owner reads its starting values on waking is left until it wakes (Task 3).

### Task 1: Move today's ZFX

- [ ] Move `Zfx/*` to `Zfx/Shaders/*`, namespace `Zetori.Zfx.Shaders.*`; tests to `Tests/Zetori.Tests/Zfx/Shaders/`.
- [ ] Rename `ZfxPanel` to `ZfxShadersPanel`, title `ZFX Shaders`. Build and tests pass. Commit.

### Task 2: Settings and rules, tests first

**Files:** `Zfx/Effects/`: `EffectGroup`, `EffectGroupInfo`, `EffectGroups`, `EffectTuning`,
`EffectSettings`, `EffectGroupSettings`, `EffectNames`, `TunedValue`, `EffectColors`.

- `EffectNames.Sort(IReadOnlyList<string> path)` returns `EffectGroup`; the path runs from the effect to its root.
- `TunedValue<T>.Original(T current)` returns the game's value; `Keep(T applied)` stores what was written; `Release()` forgets it.
- `EffectColors.Tint(Color, Color)` and `Grey(Color)` keep how bright and how clear the colour was.
- `EffectSettings.All` lists every entry; `Of(EffectGroup)` gives the group's entries; `Read(EffectGroup)` its `EffectTuning`.
- [ ] Tests for each line above and in Review Focus, then code, then commit with Task 3.

### Task 3: Adjusters, controller and patches

**Files:** `Zfx/Effects/`: `EffectController`, `EffectSorter`, `EffectLight`; `Tuning/` for the adjusters;
`Patches` beside them, one class per file.

- [ ] Check the particle, trail, brightness and grey picture adjusters in a throwaway Unity project: adjust,
  adjust again, reset, and compare with the untouched values.

### Task 4: Panel, docs and verification

- [ ] `ZfxEffectsPanel`, `PanelCatalog`, `PanelSettings`, `InGameHomeTabs`, `PanelContent`, page summary.
- [ ] `CLAUDE.md`, `docs/zfx.md`, `README.md`. Run `python Tools/verify.py`. Commit.
