# ZFX Effects engine design

## Intent

ZFX Effects stops only adjusting the game's effects and draws realistic ones in their place, so a cast
looks as modern in motion as ZFX Shaders makes the map look. It must not make the game lag.

## What the player gets

- Cosmetics are no longer part of ZFX Effects. What players wear and hold is left as the game has it.
- Each of the eight remaining groups has a style, **Game** or **Realistic**. Realistic is the default.
  Amount, Size, Speed, Brightness and Own Color work on both, and the group's switch still hides it.
- **Fire:** rolling flames, embers, smoke and heat shimmer on campfires, fireplaces and torches, and
  light on what stands near a campfire.
- **Throwables:** a packed snowball, a powder trail, and clumps and mist where it hits. Water balloons
  burst into water, lava rocks into molten pieces. Food, gifts and other throwables keep their own.
- **Water:** splash crowns, droplets, mist, foam and ripples that bend light, and drips.
- **Tagged players:** molten lava, stone chips, ice with frost, and snow.
- **Tags and high fives:** sparks and a short flash of light. **Hand taps:** dust in the game's colour.
- **Weather:** rain streaks and soft snowflakes. Leaves and blossom keep the game's pictures.
- **Map:** volcano smoke and lava, chimney and engine smoke, embers, sparks and fireworks. Effects
  that are a shape or a sign, such as hearts, stars, confetti and arrows, keep the game's look.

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
| One engine: shared layers per material, plus the game's own particles redrawn with those materials (chosen) | A handful of draws however many effects play, and new game effects are covered by name. |
| A handmade replacement for each of the game's 5,800 effects | Best fit for each, but endless and broken by every game update. |
| Only swap materials on the game's particles | Cheapest, but fire and splashes keep the game's few square particles and never look real. |

The user picked the engine, kept cosmetics out of it, and left the rest to the builder.

## How it is made

Flame, smoke and splash pictures are rendered from fluid simulations in Blender and packed into the
shader bundle. The scripts that make them live in `Tools/Effects`.

## Verification

Unit tests for sorting, budgets, emission and settings. Pictures and GPU timings from the rebuilt
Forest in a throwaway Unity 6000.2.9f1 project, for the window and for a faked headset. The real game
and a real headset still need checking by hand.
