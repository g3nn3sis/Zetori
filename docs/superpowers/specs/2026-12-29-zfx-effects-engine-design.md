# ZFX Effects engine design

## Intent

ZFX Effects stops only adjusting the game's effects and draws realistic ones in their place, so a cast
looks as modern in motion as ZFX Shaders makes the map look. It must not make the game lag.

## What the player gets

- Cosmetics are no longer part of ZFX Effects. What players wear and hold is left as the game has it.
- Each of the eight remaining groups has a style, **Game** or **Realistic**. Realistic is the default.
  Amount, Size, Speed, Brightness and Own Color work on both, and the group's switch still hides it.
- **Fire:** one full fire on campfires, fireplaces and torches, never a pile of small flames. It goes
  through stages: kindling, catching, burning, dying down and smouldering, with glowing cracks in the
  logs, embers, a smoke column, heat shimmer, and light on what stands near it.
- **Throwables:** a packed snowball and a powder trail. A hit is one burst that spreads and settles and
  leaves a patch behind: powder for snow, water for balloons, molten pieces that cool for lava rocks.
- **Water:** one splash that rises into a crown, falls and throws up a jet, with ripples that bend
  light, and drips.
- **Tagged players:** flames around the body with dripping lava, stone chips, ice with frost, and snow.
- **Tags and high fives:** a flash, a shock wave and flying sparks. **Hand taps:** dust in the game's colour.
- **Weather:** rain streaks and soft snowflakes. Leaves and blossom keep the game's pictures.
- **Map:** volcano smoke and lava, chimney and engine smoke, embers, drips, sparks and fireworks.
- None of the game's plain particle squares stay visible while Realistic is on. Particles with a
  picture, and models such as confetti and arrows, keep the game's look.

## Rules

- Only this screen changes. Nothing is sent to the room, sounds stay, and the game's effects keep
  running underneath, so anything the game does with them still happens.
- Turning Realistic, a group or the master switch off gives back exactly what the game had.
- At most 0.5 ms a frame on the development PC (RTX 4060 Ti, 1080p) in a busy scene. Far effects use
  fewer particles, those out of range draw nothing, and detail drops before the frame rate does.
- Particle numbers have a fixed ceiling. No garbage per frame.
- Both eyes match in the headset. Exported videos step with the video, not the clock.
- A missing game type, field or shader turns that one effect back to the game's and logs it once.
- Existing keys keep their names. The Cosmetics keys are dropped with the group.

## Approaches

| Approach | Trade-off |
| --- | --- |
| One engine: shared layers per material, plus the game's own particles redrawn with those materials (chosen) | A handful of draws however many effects play, and new game effects are covered without being listed. |
| A handmade replacement for each of the game's 5,800 effects | Best fit for each, but endless and broken by every game update. |
| Only swap materials on the game's particles | Cheapest, but fire and splashes keep the game's few square particles and never look real. |

The user picked the engine, kept cosmetics out of it, and left the rest to the builder.

## How it is made

Fire is a simulated 3D volume that the shader marches through, so it is whole from every side. Smoke,
snow and water are animated pictures drawn from simulations, each played once by one particle. They are
packed into the shader bundle, which makes the plugin about 8 MB larger. The scripts that make them live
in `Tools/Effects`.

The first version stacked several flame pictures and knew the game's plain squares by material name.
That looked like many small fires and left squares showing, so both were replaced.

## Verification

Unit tests for sorting, budgets, emission and settings. Pictures and GPU timings from the rebuilt
Forest in a throwaway Unity 6000.2.9f1 project, for the window and for a faked headset. The real game
and a real headset still need checking by hand.
