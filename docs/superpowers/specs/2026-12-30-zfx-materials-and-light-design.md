# ZFX materials, whole-map light and deeper effects design

## Intent

ZFX Shaders and ZFX Effects should look like a modern AAA game up close and in shade, not only in open
sun. The user asked for them to be "100x better" and approved this design on 2026-12-30. The previous
round fixed the sun, sky and lamps, so what the light falls on is now the weakest part.

## What still looks fake

Judged from renders of the rebuilt Forest, not the live game:

- Snow, rock and wood are smooth, stretched textures. Surface Detail is faint noise that fades by 16 m.
- Bounced light comes only from what is on screen, so shade is flat and can change as the camera turns.
- Snow at noon is grey, and Summer Noon looks almost the same as Natural.
- Fairy lights paint platforms solid red and green at night.
- Lava, stone and ice players look like patterned paint. Handprints look like stickers.

## Stages

1. **Real materials.** Snow, rock, bark, planks and stone get bumps, shine and fine detail at any
   distance. A surface ZFX does not recognise stays as it is now.
2. **Light from the whole map.** Bounced sun and sky light reaches shade from off screen, and daylight
   enters cabins through their openings.
3. **Brightness and colour.** Bright snow, deep but readable shade, softer fairy lights, and scene
   presets that differ at a glance.
4. **Effects with depth.** Glowing cracks sunk into lava players, ice that can be seen into, and prints
   and snowball hits that dent the snow. Smoke and splashes take light from the sun and nearby fires.

Each stage ends with before and after pictures on several maps.

## Rules

- Player colours stay readable. Natural Classic and Clear View do not change.
- Performance, Balanced and the headset cost about what they do now: at most 10% more. Quality and Ultra
  get the full version. A busy scene of effects stays near 0.5 ms at 1080p on the development PC.
- Maps with one fixed painted light, such as City and Caves, keep it.
- Only this screen changes. The game's materials, meshes and lights are read, never changed.
- Existing config keys keep their names. New settings load with the preset's value.
- Both eyes match in the headset. Exports step with the video.
- Material textures must allow redistribution, and are listed in `THIRD_PARTY_NOTICES.md`.

## Not goals

Direct3D 12 ray tracing, which the owner is looking into, stylised filters, cosmetics, and new map models.

## Approaches

| Approach | Trade-off |
| --- | --- |
| Materials and whole-map light first, then colour and effects (chosen) | Fixes the weakest part of every picture. The download grows. |
| More effects and sliders on today's surfaces | Quick, but every close shot still shows smooth textures and flat shade. |
| Replace the game's own materials | Full control, but breaks with game updates and touches gameplay visuals. |

## Left to the builder

How surfaces are recognised, how whole-map light is stored and refreshed, texture sources and sizes,
tuning values and class names.

## Verification

Unit tests for logic without Unity types. Pictures and GPU timings from the rebuilt maps, in the window
and in a faked headset. The live game and a real headset still need checking by hand.
