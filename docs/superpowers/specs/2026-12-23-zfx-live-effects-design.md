# ZFX live effects design

## Intent

ZFX reacts live to what happens in the game, so casts look better than any other spectator mod:
light shafts that move, a ground that answers rain and snow, and game effects that light the world.

My reading of "live rays" is moving light shafts. Light cast by live things (lava, lightning, tag
bursts) is covered by stage 4.

## Stages

Built in this order. Each one builds green, works on its own and is committed on its own.

1. **Live rays.** Shafts that drift and flicker through trees and mist. They show when the sun or
   moon is off screen or behind the camera, and they are cut by what stands in front of the light.
2. **Rain.** Rings on puddles, splashes where hands tap wet ground, puddles that fill while it
   rains and dry slowly afterwards, wet surfaces that darken. Ground under a roof stays dry.
3. **Snow.** On the Mountains map: sparkle, falling flakes, handprints and trails that fill in.
   The game has no snow weather, so the map decides.
4. **Game effects.** Lava glow, lightning flashes, water ripples, and light from tag bursts,
   snowballs, fireworks and lamps.

## Rules

- Players never get snow, puddles or gloss, so their colours stay readable.
- Each stage has its own switch in the ZFX panel, and Clear View turns all of them off.
- Keep Frame Rate and the quality levels scale the cost, separately for window and headset.
- Both eyes match in the headset.
- Existing config sections and keys keep their names. Saved looks without the new keys load with
  the defaults.
- Everything is drawn on this screen only. Nothing is sent to the room.
- Game data is read, never changed. A missing game type or field turns that one effect off and
  logs it once.

## Goals and non-goals

Goals: visible, live reaction to weather and game events, at the frame rates ZFX holds today.

Not goals: hardware ray tracing, changing the game's materials or meshes, new weather the game
does not have, and anything that changes what other players see.

## Approaches

| Approach | Trade-off |
| --- | --- |
| Extend the ZFX passes, fed with data read from the game (chosen) | One renderer, one set of switches and quality levels. Rays only know what the camera sees, so things off screen need their own data. |
| Spawn Unity particle systems, decals and lights in the world | Simple for flakes and splashes, but the game's baked materials ignore added lights, and the objects need their own quality and headset handling. |
| Replace the game's material shaders | Best ground detail, but large, breaks with game updates and risks player readability. |

## Verification

The game cannot be launched here. Each stage gets unit tests for its pure logic, the Release build
and `Tools/verify.py`, and renders from a throwaway Unity 6000.2.9f1 project. The look, frame rate
and headset view still need checking in game.

## Left to the builder

Shader techniques, buffer formats, tuning values, control names and which existing class owns
each piece of game data.
