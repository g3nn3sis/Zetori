# ZFX new light plan

**Spec:** [2026-12-29-zfx-new-light-design.md](../specs/2026-12-29-zfx-new-light-design.md)

Each task ends with the Release build, the tests, `Tools/verify.py`, Forest renders and a commit.

- [ ] **1. Light.** `ZfxView`, `ZfxLighting.hlsl`, `OpaquePicture` (a copy taken after the opaque pass),
      half-float pictures and history, lit bounce and reflections. The headset leaves Own Light out at
      Performance (`ZfxBudget.Relights`). Test: `ZfxBudget.Relights` per quality.
- [ ] **2. Presets.** `ZfxControls` defaults, `ZfxPresets`, `ClassicLook`, `ZfxSettings.Upgrade`, photos.
      Tests: Classic and Clear View keep every old value; an untouched old Natural moves; a changed one,
      and Natural Classic picked on purpose, stay.
- [ ] **3. Effects that light.** `EffectGlow` and `EffectGlows` in the engine, offered by recipes and
      `FireSeat`, read by `LampFinder`. Test: a glow fades out and frees its slot.
- [ ] **4. Bigger moments.** Recipe sizes, distance growth, and `TaggedSkin` with a skin shader.
      Test: growth stays 1 up close and is capped far away.
- [ ] **5. Ground.** Rings and shelter in `ZfxLighting.hlsl`, `RainFall` splashes, sparkle, `SnowPrint`.
      Test: rain splash rate and range; prints only on snow.
- [ ] **6. Cost, headset and docs.** Time all levels, stereo against mono, README, CLAUDE.md, What's New.

## Review focus

- See-through things over relit ground at night: flame, glass and nametags keep their own colour.
- Bounce fed from the last frame must not grow brighter by itself.
- No lamps, no surfaces or no sky cover: the look falls back, never black.
- Camera cuts and resized windows start without old history.
- A headset at Performance costs no more than before.
