# ZFX real lighting design

## Intent

ZFX guesses what it lights: normals from depth, colours from the picture, shine from direction. This
gives it the real thing, then uses it to replace the map's baked light with light from the current sky.
Direct3D 12 ray tracing is the owner's own follow-up and is not part of this.

## Stages

1. **Real surfaces.** Opaque objects are drawn once more with a ZFX shader that keeps each game
   material's textures and records base colour, normal, glow, shine and whether it is a player.
   Where it disagrees with the game's depth or the material is unknown, ZFX guesses as before.
2. **Own light.** Outdoors, the baked light is divided out and replaced by the sun or moon, the sky and
   traced bounce. A map drawn straight down tells ZFX what is under a roof: there the baked light stays.
   Colour from baked lamps is kept. Players are relit less, so their colours stay true.
3. **Lamp light.** Live lights, campfires, glowing objects and tagged players cast light with traced
   shadows. Glowing surfaces also count for more in bounced light.

## Rules

- Clear View uses none of it. `Own Light` and `Lamp Light` are sliders, `Real Surfaces` a switch.
- Existing keys keep their names. Both eyes match. Quality levels scale the cost.
- The game's materials and lights are read, never changed.

## Approaches

| Approach | Trade-off |
| --- | --- |
| Redraw with an override shader that reads the game's material values (chosen) | Exact data for one extra scene pass. Unusual materials fall back to guessing. |
| Replace the game's shaders | One pass, but breaks with game updates and touches gameplay visuals. |
| Read the lightmaps only | Cheap, but covers static objects only and gives no normals or players. |

## Verification

Renders of the real Forest, rebuilt from the installed game's own files in a throwaway Unity project
that is never committed, plus unit tests for pure logic. The game and headset still need checking by hand.
