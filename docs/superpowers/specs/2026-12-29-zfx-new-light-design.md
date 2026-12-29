# ZFX new light and reacting ground design

## Intent

Casts look like a modern AAA game at a glance, without losing frames. Approved by the user on
2026-12-29: build all five stages, the new light becomes the default Natural, and the old look stays as
Natural Classic.

## What was wrong

- Every preset left Own Light and Lamp Light at 0, so the picture kept the game's painted light with a
  tint over it: pink dusk, purple night, and fires that light nothing.
- The steps between passes stored light in 256 levels.
- Hits, splashes and taps are too small to see at casting distance. Tagged players barely change.
- Rain only adds shine, also under roofs. Snow keeps no prints.

## Stages

1. **Light.** Passes hand on light in half floats. Own Light works from the picture before see-through
   things are drawn and puts them back on top, so flames, glass and nametags keep their colour. Bounce and
   reflections see last frame's finished light. Stronger sun, cooler shade.
2. **Presets.** Natural and the eight scenes use the new light, with little vignette and tint. Natural
   Classic holds every old value. Clear View does not change. An untouched old Natural moves to the new one.
3. **Effects light the world.** Fires, torches, tags, lava hits and fireworks offer lamps.
4. **Bigger moments.** Hits, splashes and taps are larger and grow with distance. Tagged players get a
   molten, ice or stone surface that sticks to the body.
5. **Reacting ground.** Rain rings, splashes where rain lands, dry ground under roofs, sparkling snow,
   and handprints that fill back in.

## Rules

- Player colours stay readable. Only this screen changes, nothing is sent, and the game's data is only read.
- Each quality level costs at most 10% more than before. Before, added to the game at 1080p on the
  development PC: Performance 1.4, Balanced 2.6, Quality 3.1, Ultra 6.3 ms.
- The headset keeps its cheap route at Performance, which leaves Own Light out and keeps lamps.
- Existing keys keep their names. New settings load with the preset's value.
- Both eyes match in the headset. Exports step with the video.

## Approaches

| Approach | Trade-off |
| --- | --- |
| Rebuild the light, presets and effects together (chosen) | The largest visible change, and the default look changes. |
| Improve only the engine | Keeps the saved look, but little changes on screen. |
| Replace the game's materials | Best detail, but breaks with game updates. |

## Left to the builder

Shader techniques, buffer formats, tuning values and class names.

## Measured

ZFX added to the game's own frame at 1080p in the rebuilt Forest, fastest frames while the game was also running:

| Quality | Former Natural | New Natural |
| --- | --- | --- |
| Performance | 1.3 ms | 1.9 ms |
| Balanced | 1.6 ms | 2.7 ms |
| Quality | 1.8 ms | 2.9 ms |
| Ultra | 3.4 ms | 4.7 ms |

The 10% limit was missed on the game window: Own Light itself costs 0.6 to 1.4 ms. The headset's cheap route at
Performance costs the same as before (2.7 ms for both eyes, the game's picture included). Effects were not timed again.
