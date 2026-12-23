# ZFX Shaders and ZFX Effects design

## Intent

Split ZFX in two. **ZFX Shaders** is today's panel under a clearer name. **ZFX Effects** is new: it
changes how the game's own effects look on this screen, so a cast looks the way the caster likes and
effects that clutter the view can be turned down.

## What the player gets

- `Zfx/Shaders/` holds today's code and `Zfx/Effects/` the new code. Saved settings, panel positions
  and tips carry over, so `PanelId.Zfx` and the `ZFX` config section keep their names.
- The ZFX Effects panel sits under ZFX Shaders on desktop and on the headset's Look tab. It has a master
  switch and one fold per group: Fire, Tagged Players, Tags & High Fives, Hand Taps, Cosmetics,
  Throwables, Water, Weather, and Map & Everything Else.
- Each fold's own switch shows or hides the group. Inside are Amount, Size, Speed, Brightness and an
  optional colour. Campfires are models, so Amount leaves them alone.
- Everything starts as the game has it. Turning a group or the master switch back restores the game's
  own values.
- Recoloured fire and tagged players also change the light ZFX Shaders casts from them.
- Look Presets saves both panels. Picking a shader preset leaves effects alone.

## Rules

- Only this screen changes. Nothing is sent to the room, sounds stay, and hidden effects keep running,
  so anything the game does with them still happens.
- Nothing is searched for or touched while every group is as the game has it.
- When the game changes an effect itself, that becomes the new starting point, never the adjusted value.
- Replays never record an adjusted colour.

## Not goals

New artwork or replacement effects, sounds, and per-cosmetic settings.

## Approaches

| Approach | Trade-off |
| --- | --- |
| Adjust each effect's own particle, trail and flame values (chosen) | Covers nearly every effect with one set of controls. Coloured textures can only be tinted. |
| Replace effects with Zetori's own | Full control, but needs artwork for each effect and breaks when the game adds one. |
| Recolour effects in the ZFX shader passes | No game objects touched, but cannot change amount, size or speed, and cannot tell groups apart. |

## What the game files show

Of 5853 particle effects in the game's files, over 5300 use the game's own shader, mostly with a plain
white material, so their colour comes from the particle settings. Others use `_TintColor` or `_Color`.
Campfire flames are three meshes with a picture in a shared texture array.

## Verification

Unit tests for sorting, colour maths, remembering original values and settings. A throwaway Unity
6000.2.9f1 project checks the adjusters on real particle systems. The look still needs checking in game.
