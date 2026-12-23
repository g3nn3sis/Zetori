# ZFX Realism and Live Sky Implementation Plan

**Goal:** Natural and Clear View only, a calculated Day & Night sky, and eight new ZFX effects.

**Architecture:** `Sky/Live/` turns the game clock into a sun, moon and night, and bakes atmosphere,
clouds and galaxy into textures that `ZetoriSky.shader` composes. ZFX reads the resulting sky map and
light as it does today. World shadows reuse the cover map; the other effects extend existing passes.

**Tech Stack:** C# / net48 BepInEx, Unity 6000.2.9f1 URP render graph, HLSL, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-23-zfx-realism-design.md`

## Global Constraints

- Warnings are errors. `python Tools/verify.py` passes before every commit. Commit on `master`, no AI attribution.
- Comment-free C# with the license header, one type per file, `internal sealed`.
- No renamed config keys. No per-frame allocations. Both eyes match.

## Review Focus

- A config on a removed preset name: sliders survive and the panel still offers both presets (Task 1).
- Clock jumps, holds and wraps at midnight: the sun never runs backwards or skips (Task 2).
- The clock crossing midnight while the night is on screen: stars and moon must not change (Task 2).
- The day/night manager missing, as in menus: the sky shows a plain day (Task 2).
- Headset: one brightness for both eyes, and no camera jitter (Task 4).

## Tasks

- [x] **1. Presets.** `Zfx/Looks/ZfxControls.cs` defaults, `ZfxPresets.cs`, `FormerNatural.cs`, `ZfxSettings`, hints, docs.
      Tests: only Natural and Clear View exist; Clear View keeps every former value; an untouched former Natural is recognised and a changed one is not.
- [x] **2. Live sky.** `Sky/Live/SunTurn.cs` (slot position to turn), `NightPlan.cs` (night number to moon phase, clouds, star seed),
      `LiveSky.cs`, `Rendering/LiveSkyMaps.cs`; `ZetoriLiveSky.hlsl`, new bake passes in `ZetoriSkyMap.shader`; `TimeManager.TryReadDay`.
      Tests: turn rises through a whole day, wraps, matches sunrise, noon and sunset; plans repeat per night; some nights have no moon.
- [x] **3. Light effects.** World Shadows, Cloud Shadows, Leaf Glow, Surface Detail, with player masking.
- [x] **4. Air and lens.** Distance Haze, Sun Dust, Eye Adjustment, Steady Edges.
- [x] **5. Renders.** Throwaway Unity project running the mod's own sources; judge every hour and effect, both eyes compile.
- [x] **6. Docs and verification.** `docs/zfx.md`, `README.md`, `CLAUDE.md` layout, full verify, commits per part.
