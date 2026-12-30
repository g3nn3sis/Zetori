# ZFX Brightness and Colour Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Bright snow, deep but readable shade, soft fairy lights, and scene presets that differ at a glance.

**Architecture:** No new passes. Sun and sky strength, eye adjustment and painted lamp colour change only where Own Light runs. The
presets are then retuned as lit scenes: hour, sky, air and exposure. A new control, Lamp Color, sets how strongly coloured lights tint
what they shine on. Its absence from a saved config marks an install whose untouched preset should move to the new values.

**Tech Stack:** C# net48, Unity 6000.2.9f1 URP, HLSL, xUnit, the render probe.

**Spec:** [2026-12-30-zfx-materials-and-light-design.md](../specs/2026-12-30-zfx-materials-and-light-design.md), stage 3.

## Where it stands

Measured on the 640x360 preset photos in `Resources/Previews`, all from one camera. Difference is the mean Lab distance on a 32x18 copy.

- The brightest 5% of Natural starts at 200 of 255, and at 165 in First Light and Last Light. Nothing reaches white, so snow looks grey.
- Natural and Summer Noon differ by 2.8, First Light and Last Light by 5.8. ZFX off and Clear View differ by 7.2.
- Eye adjustment aims every scene at the same middle grey, which darkens snow and evens out the presets.
- `ZfxNightLamps` keeps only the warm part of the painted light at full strength, so red bulbs paint a platform (132, 32, 40).

## Global Constraints

- Natural Classic and Clear View stay pixel-identical. So does any look with Own Light at 0.
- City, Caves and other maps with one painted light keep it.
- Presets differ by hour, sky, air and light, never by a colour filter: Temperature, Tint and the tone hues stay at Natural's values.
- Player colours stay readable in every preset.
- GPU cost does not rise by more than 0.05 ms at 1080p at any quality, or in the headset.
- `ZfxHeadset.hlsl` gets the same change wherever it has its own copy of the code.
- Existing config keys keep their names. A slider the user has moved is never changed.
- No comments except the license header, one type per file, zero warnings, no allocation per frame.
- Commit on `master` with no AI attribution. Every commit passes `python Tools/verify.py`.

## Review Focus

- The user changed one slider of a preset: every slider stays as it was after the update (Task 4).
- The user picked Last Light and changed nothing: they get the new Last Light, not Natural (Task 4).
- A snow player or white cosmetic on sunlit snow: still has an edge and does not melt into white (Task 1).
- The camera goes from a dark cabin to bright snow: no flash of pure white (Task 1).
- A map without snow, such as Canyon or Beach: does not come out too bright (Tasks 1 and 3).

## Files

| File | Responsibility |
| --- | --- |
| `Zfx/Shaders/Rendering/OwnLightStrength.cs` | Sun and sky strength by sun height |
| `Zfx/Shaders/Rendering/EyeRange.cs` (new) | How far eye adjustment may darken or brighten a look |
| `Zfx/Shaders/Looks/ZfxControl.cs`, `ZfxControls.cs`, `ClassicLook.cs` | The Lamp Color control and Natural's values |
| `Zfx/Shaders/Looks/ZfxPresets.cs` | The scene presets |
| `Zfx/Shaders/Looks/FormerPresets.cs` (new) | Each scene preset's values before this change |
| `Zfx/Shaders/ZfxSettings.cs` | Moves an untouched preset to its new values |
| `Tools/Shaders/Assets/Zetori/ZfxLighting.hlsl` | Shade, painted lamps |

### Task 1: Bright snow and deep shade

**Files:** Create `Zfx/Shaders/Rendering/EyeRange.cs`. Modify `OwnLightStrength.cs`, `ZfxView.cs`, `ZfxLighting.hlsl`, `ZfxControls.cs`.
Test: `Tests/Zetori.Tests/Zfx/Shaders/Rendering/EyeRangeTests.cs`.

**Produces:** `EyeRange.Darkest(float ownLight)`, returning today's `EyeDarkest` at 0 and a value nearer 0 at 1.

- [ ] Extend the probe with one fixed view per map (Forest, Mountain, Canyon, Beach) that prints the brightness of sunlit snow, shaded
  snow and shaded bark, and the share of clipped pixels. Record today's numbers in the ledger.
- [ ] Write `ALookWithoutOwnLightKeepsTheFormerRange` and `OwnLightDarkensBrightScenesLess`. Run them, expect a failure to compile.
- [ ] Add `EyeRange`, pass it in `ShaderIds.Eye`, and run the tests again. Expect a pass.
- [ ] Tune sun, sky, shade and Natural's exposure until, in Natural at noon in Forest: sunlit snow is 225 to 242, shaded snow 95 to 150
  and bluer than the sunlit snow, shaded bark at least 28, and clipped pixels under 0.5%.
- [ ] Check Canyon and Beach at noon: clipped pixels under 1%. Check a white player on sunlit snow by eye.
- [ ] Check Natural Classic, Clear View and Own Light 0 with `same.py`. Expect 0 changed pixels.
- [ ] Rebuild the shaders, build, test, commit.

### Task 2: Soft fairy lights

**Files:** Modify `ZfxControl.cs` (new member last, before `Count`), `ZfxControls.cs`, `ClassicLook.cs`, `ZfxView.cs`, `ZfxLighting.hlsl`,
`GlowScanner.cs`. Test: `ZfxLooksTests.cs`.

**Produces:** `ZfxControl.LampColor`, "Lamp Color", in the Light group after Lamp Light, 0 to 1. Natural 0.4, Classic 1.
Description: "How strongly coloured lights, like fairy lights, tint what they shine on. Low is a soft glow, high is full colour."

- [ ] Write `ClassicKeepsFullLampColor`. Run it, expect a failure to compile. Add the control, expect a pass.
- [ ] Blend painted lamp light, and the light of coloured glowing things, toward a warm white of the same brightness by `1 - LampColor`.
  Fires and lava players keep their colour. Limit the brightness of painted lamp light so a platform keeps its wood grain.
- [ ] Night in Forest: the red platform's strongest channel is at most 1.8 times its weakest (now 4.1), and the bulbs keep their colour.
- [ ] At Lamp Color 1 the night picture matches the one before this task, 0 changed pixels.
- [ ] Rebuild the shaders, build, test, commit.

### Task 3: Presets you can tell apart

**Files:** Modify `ZfxPresets.cs`, `OwnLightStrength.cs` if low sun needs it, `Resources/Previews/*.jpg`. Test: `ZfxLooksTests.cs`.

| Preset | What tells it apart |
| --- | --- |
| Natural | The game's own time of day, clear and balanced |
| First Light | Cold blue shade, low white mist, pale gold on the treetops |
| Summer Noon | The brightest: hard short shadows, deep blue sky, sharp cloud shade |
| Morning Mist | Trunks fade into white, wide beams |
| After The Rain | Dark soaked ground, mirror puddles, broken cloud |
| Last Light | Low amber sun on cliffs and trunks, long blue shadows |
| Afterglow | No sun, violet sky light on the snow |
| Full Moon | Silver-blue snow, sharp moon shadows |
| Milky Way | Near black ground under a bright galaxy |

- [ ] Write `ScenePresetsLeaveTheColourFiltersAlone`: every preset with a sky keeps Natural's Temperature, Tint, Shadow Hue, Shadow
  Tint, Highlight Hue and Highlight Tint. It passes today and guards the tuning.
- [ ] Tune the values until every pair among the nine differs by at least 12 on the photo view (`apart.py`).
- [ ] Check every preset from three more Forest views and on Mountain, by eye. A red, a blue and a black player stay readable in each.
- [ ] Update the descriptions to match, retake all preview photos and `looks.jpg`, build, test, commit.

### Task 4: Updated installs get the new look

**Files:** Create `Zfx/Shaders/Looks/FormerPresets.cs`. Modify `ZfxSettings.cs`. Test: `ZfxSettingsTests.cs`.

**Consumes:** `ZfxControl.LampColor`. **Produces:** `FormerPresets.Find(string name) : ZfxLook?`, the values as of commit 076ac48.

- [ ] Write `AnUntouchedPresetMovesToItsNewValues` (Natural and Last Light), `AChangedPresetKeepsItsSliders`,
  `AnUpdateRunsOnce` (the config already has Lamp Color) and `ClassicAndClearViewDoNotMove`. Run them, expect the first to fail.
- [ ] In `Upgrade`, when Lamp Color is not stored and every stored control matches the former preset, use the new preset.
- [ ] Saved looks and main presets load the values they hold, with Lamp Color filled from their preset. Run all tests, expect a pass. Commit.

### Task 5: Cost, documents and review

- [ ] Time Performance, Balanced, Quality, Ultra and the headset, old against new, run alone. Limit: 0.05 ms more.
- [ ] Render City and Caves: they keep their painted light, and differ from before only by Natural's new exposure.
- [ ] Render both eyes, and a 60-picture export: no flicker, both eyes match as before.
- [ ] Update `CLAUDE.md` and `README.md` where they describe presets or lamps.
- [ ] One fresh reviewer for the whole change, one fix pass, build, install, and report with before and after pictures.
