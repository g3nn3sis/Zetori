# ZFX Effects with Depth Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Glowing cracks sunk into lava players, ice that can be seen into, prints and snowball hits that dent the snow, and smoke and splashes lit by the sun and nearby fires.

**Architecture:** Three changes inside the existing effect shaders, with no new passes or layers. Player skins trace the view ray a few
centimetres into their pattern. Snow marks are a height field that is seen at an angle, shaded and shadowed. Every effect vertex reads
eight lamps and the sun cover map, so soft effects take fire light and lose the sun in shade.

**Tech Stack:** C# net48, Unity 6000.2.9f1 URP, HLSL, xUnit, the render probe.

**Spec:** [2026-12-30-zfx-materials-and-light-design.md](../specs/2026-12-30-zfx-materials-and-light-design.md), stage 4.

## Global Constraints

- The busy scene of `ZfxProbe.FxCost` costs at most 0.1 ms more at 1080p than before this stage (0.52 ms).
- Lava, stone and ice players stay as easy to tell apart as before, from near and far. Lava players keep no flames.
- With ZFX Shaders off, effects still work: the glows of the effects themselves light the smoke, and nothing is shaded by the cover map.
- Both eyes match. Movement steps with the video in an export, as today.
- No new settings. No comments except the license header, one type per file, zero warnings, no allocation per frame.
- Commit on `master` with no AI attribution. Every commit passes `python Tools/verify.py`.

## Review Focus

- A tagged player far away or at a grazing angle: no shimmer, stretched streaks or black pixels (Task 2).
- Seams in the body's texture coordinates: no visible cuts (Task 2).
- A print on a steep slope, on a wall, or seen from the side: does not float or smear past its edge (Task 3).
- ZFX Shaders turned off while effects run, or the map unloaded: no stale shadow map or lamps (Task 1).
- Smoke right on top of its own fire: does not burn out to white (Task 1).

## Files

| File | Responsibility |
| --- | --- |
| `Zfx/Effects/Engine/Drawing/EffectLamps.cs` (new) | Picks the eight lamps that matter and hands them to the effect shaders |
| `Zfx/Effects/Engine/Drawing/EffectShade.cs` (new) | Hands the sun cover map to the effect shaders |
| `Zfx/Shaders/Lamps/LampBoard.cs` | Takes the number of lamps it keeps |
| `Zfx/Shaders/ZfxController.cs` | Offers its lamps and sun cover to the effects |
| `Tools/Shaders/Assets/Zetori/ZfxEffect.hlsl` | Lamp light and sun reach for every effect vertex |
| `ZfxEffect.shader`, `ZfxEffectBend.shader`, `ZfxPlume.shader`, `ZfxEffectPatch.shader` | Use them |
| `ZfxTaggedSkin.shader` | Cracks, crevices and ice with depth |

### Task 1: Smoke and splashes take light

- [ ] Photograph smoke, a splash and a snow burst beside a campfire at night, and smoke in shade and sun by day, as the before pictures.
- [ ] `LampBoard(int most)`. `EffectLamps.Apply(EffectGlows own, LampBoard? map, Vector3 viewer)` sets `_ZfxEffectLamps`,
  `_ZfxEffectLampColors` (8 each) and `_ZfxEffectLampCount`, from the map's board when ZFX Shaders light lamps, else from the effects' own glows.
- [ ] `EffectShade.Apply(Texture? cover, Matrix4x4 map, float range)` sets the cover map, or turns it off when there is none.
- [ ] Vertex: gather light, its main direction and sun reach. Fragments multiply the sun by the reach and add the lamps.
- [ ] Smoke and snow near a fire at night are clearly lit from its side and unlit away from it. Smoke in shade loses its sunny side.

### Task 2: Lava, stone and ice with depth

- [ ] Before pictures of the three at 1.5 m, 5 m and 15 m, by day and night.
- [ ] Trace the view ray through the crack pattern: about 8 steps for lava and stone, 5 slices through three-dimensional cracks for ice.
  The depth fades out as a pixel grows past 4 to 11 mm of the body.
- [ ] Two views 15 degrees apart: the bottom of a crack shifts against its edge. At 15 m the picture stays as before within its noise.

### Task 3: Snow that dents

- [ ] Hand prints: traced hollow, raised lip, sun shadow inside, light from lamps at night.
- [ ] Snowball hits: a crater with a thrown-up rim and lumps, on any surface.
- [ ] Pictures at low sun, noon and night, from above and at a low angle.

### Task 4: Cost, documents and review

- [ ] `FxCost` old against new, headset pictures of both eyes, one export strip.
- [ ] Update `CLAUDE.md` and the hint in `EffectGroupSettings` where they no longer fit.
- [ ] One fresh reviewer, one fix pass, build, install, report with pictures.
