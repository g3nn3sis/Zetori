# ZFX and skies

ZFX has two parts. **ZFX Shaders** is Zetori's shader engine. It adds its own passes to the game's
render pipeline, after the world is drawn and before the panels and overlays. **ZFX Effects** changes
how the game's own effects look. Below, ZFX on its own means ZFX Shaders.

## Using it

- **Preset** picks a finished look. Every slider then holds that preset's values, so you can change one
  thing and keep the rest. **Natural** and **Clear View** follow your own sky. The other eight are
  scenes: they also set the hour, moon, clouds and air in Skies, and hold the map's light there. Your
  own sky comes back when you return to Natural or Clear View. **Restart From Preset** undoes your changes.
- The **Look Presets** panel, under ZFX and Skies, saves every ZFX Shaders, ZFX Effects and Skies setting under a name.
  Looks are files in `Zetori\Looks\`, so you can share them by copying one there. They are separate from
  the main presets, which neither save nor change ZFX and Skies. The look you last saved or loaded stays
  after a restart, even with Autosave off.
- The scenes are built on Natural and change only what their hour and weather need. No preset uses **Own Light**
  or **Lamp Light**: raise those sliders to add them.
- **Strength** blends between the plain game and the full look.
- **Quality** sets how many rays and steps are used, separately for the game window and the headset.
  With **Keep Frame Rate** on, ZFX steps down when the game falls behind and back up when there is room.
  With a headset on it lowers the game window first, then the headset. If a higher level turns out too slow, it waits longer before each new try.
- **Clear View** turns off everything that costs time or hides players. Use it for ranked play.
- **Steady Picture** blends each frame with the last few, so edges and leaves stop shimmering.
- **Real Surfaces** draws the map once more to read its true colours, shapes and shine. Own Light needs it.
  With a headset on, Performance and Balanced skip it unless Own Light or Lamp Light is used.
- Steady Picture, vignette, colour fringe, depth of field and motion blur never run in the headset.
  Smooth Edges is skipped there when the game already smooths edges itself (MSAA).

## What the ray tracing is

Gorilla Tag runs on Direct3D 11, which has no hardware ray tracing. ZFX traces rays in the shader
against the depth of the picture instead. Rays can only hit what the camera sees: something off
screen or behind another object casts no shadow, bounces no light and is missing from reflections.
Reflections fall back to the sky there.

| Effect | How it works |
| --- | --- |
| Ambient Shadows, Bounce Light | Rays over the hemisphere of each surface, gathered over several frames and denoised |
| Own Light | Divides the light painted into the map out of the picture and puts sun or moon, sky and bounced light in its place. Coloured light from lamps in the map stays |
| Lamp Light | Up to 24 of the nearest fires, live lights, glowing things and lava players. Each pixel picks one per frame and traces its shadow |
| Sun Shadows | Rays toward the sun or moon of the current sky |
| World Shadows | Trees, roofs and rocks shade the ground, softer the further away they are. Players cast theirs through Sun Shadows |
| Cloud Shadows | Shade that drifts over the map by day, and stops while it rains |
| Leaf Glow, Surface Detail | Green surfaces light up with the sun behind them, and bark, rock and ground get a fine grain. Both skip players |
| Distance Haze, Sun Dust | Far things take on the sky's colour, and specks near the camera catch the sun |
| Eye Adjustment | Measures the picture and slowly evens out dark and bright places. Both eyes share one value |
| Live Rays | Drifting shafts of sun or moon light, cut by the trees and roofs around you. `0` turns them off |
| Reflections, Puddles | One mirror ray per pixel, spread by roughness, with a sky fallback |
| Sky Light | The current sky's colours light the map |
| Colour | A lookup table baked on a worker thread when a slider changes |

World Shadows, Live Rays, Leaf Glow and Sun Dust share cover maps: the world seen from the sun, players
left out. A sharp one reaches 40 m from the camera and a coarser one 170 m, blended where they meet.
Own Light has the same pair seen from straight above. At most one of the four is redrawn per frame,
when you move, the light turns, the map changes or it gets old. They are centred on the camera on the
game window, so a headset player far from that camera gets the coarser ones, and past 170 m
everything counts as open and lit.

With Real Surfaces on, `ZfxSurface.shader` redraws every opaque object with the game's own material
values and records base colour, normal, glow and shine, and marks players. Where that disagrees with
the game's depth, or a material is unknown, ZFX guesses: colour from the picture, shape from depth and
shine from the direction a surface faces. Surfaces that write no depth, such as some glass and water,
are treated as what is behind them. The redraw must match what
the game shows: an override shader ignores `Cull [_Cull]`, so `SurfaceIsHidden` does it per pixel, and
`SurfaceIsUnseen` drops every pixel that is not at the game's own depth, such as the see-through part of
a flame or of any shader ZFX does not know.

Own Light also draws a map from straight above, to tell what is under a roof. There the map keeps its
own light. Players are relit less than the map, so their colours stay true.

## ZFX Effects

Each group has a switch that shows or hides it, and Amount, Size, Speed, Brightness and Own Color.
Everything starts as the game has it, and only your screen changes.

| Group | What is in it |
| --- | --- |
| Fire | Campfires, fireplaces and torches |
| Tagged Players | The lava, rock, ice and snow that comes off tagged players |
| Tags & High Fives | Tag bursts, high fives and fist bumps |
| Hand Taps | Dust and other effects where hands hit a surface |
| Cosmetics | Particles and trails from what players wear and hold, in replays too |
| Throwables | Trails and hits from snowballs, slingshots and other thrown things |
| Water | Splashes, ripples, bubbles and drips |
| Weather | Rain, falling snow, leaves and blossom |
| Map & Everything Else | The volcano, fireworks, smoke and the rest |

- Hidden effects keep running and keep their sounds. They are only left out of the picture.
- Own Color replaces the colour of plain particles and campfire flames. Particles drawn with a
  coloured picture, such as leaves, are only tinted.
- Own Color and Brightness on Fire and Tagged Players also change the light ZFX Shaders casts from them when Lamp Light is on.
- An effect that appears for the first time can take a few seconds to change.

`EffectController` does nothing until a group is changed. It then looks for effects every few seconds
and adjusts them a few at a time. `EffectSorter` picks the group from the components above an effect,
then `EffectNames` from the object names. Every value goes through `TunedValue`, which remembers what
the game had, so changes never add up and can always be undone. An effect the game reuses or rewrites
while it plays needs a patch in `Zfx/Effects/Tracking/` that calls `EffectController`.

## Skies

Zetori draws its sky on the game's own sky meshes, so it works in every map that has one.

**Day & Night** is calculated, not painted. The sun follows the game's clock, and the clouds, light and
mist take its colour. Every night has its own stars, galaxy and moon phase, and every day its own
clouds. Rain closes the sky. The slow parts are baked into small textures: the air each frame, the
galaxy once a night, and the clouds a few tiles at a time. The code is in `Sky/Live/`.

**Hold Time** keeps Day & Night at one **Hour**, with the same clouds every day, and **Moon** picks its
phase. The scene presets use both.

For a painted sky you pick, **Match World Light** also sets the map's baked lighting to suit the sky, on your screen only.

To add your own, drop a JPG or PNG panorama that is twice as wide as it is tall into `Zetori\Skies\`.

### Adding a built-in sky

1. Prepare the image: `python Tools/Skies/prepare.py source.png Resources/Skies/name.jpg`. This closes
   the seam and smooths the poles. It needs Pillow and NumPy.
   Add `--sun longitude height radius` to redraw a sun that came out oval, and `--soft` for a sky of
   light without hard edges.
2. Add an entry to `Sky/SkyCatalog.cs`. `SunLongitude` is the sun's place across the image from 0 to 1,
   `SunHeight` its angle above the horizon in degrees.
3. Add `Resources/Previews/sky-name.jpg`, a 640 by 360 picture of the sky over Forest. The headset menus show it.

Three built-in skies are ElevenLabs paintings. Scripts paint the other nine, most of them from those.
`Tools/Skies/prompts.md` lists which, with the prompts and commands. An entry whose image is not in the
build is hidden.

## Changing the shaders

The sources are in `Tools/Shaders/Assets/Zetori`. The plugin loads the compiled bundle in
`Resources/Shaders`, so rebuild it after a change:

```powershell
python Tools/build-shaders.py
```

This needs Unity 6000.2.9f1 with Windows build support, the version the game uses. Set `ZETORI_UNITY`
if it is not in the default Hub folder. A game update to another Unity version needs a rebuild with that version.

`Zfx/Shaders/Rendering/ZfxStep.cs` lists the passes in the order they appear in `Zfx.shader`. Keep both in step.
Headset rendering is single-pass instanced: textures use the `_X` macros and the `ZFX_STEREO` and
`ZETORI_STEREO` keywords, because Unity strips its own stereo variants from a project without XR.

## In-game checks

- ZFX Effects, each group in turn: change every slider, then **Reset Panel**, and the effect must look as before.
- Hide Tagged Players and Cosmetics, play a replay and stop it: they must stay hidden. Show them again: they must come back.
- Fire with Own Color at the Forest campfire: the flames keep their shape, and their light changes too.
- Rain, a splash, a tag, a hand tap, a snowball hit, fireworks and the volcano each follow their own group.
- Game window and headset: load every preset in Forest, then in Caves, Canyons, Clouds and Beach.
- Headset with **Headset** off and **Window Quality** on Ultra: within a few seconds of dropped frames the panel says the game window runs lower.
- Headset: check both eyes match, and that the panel, tablet and hands stay readable.
- Live Rays in Forest, Canyons and Caves, both eyes, and during a replay.
- Join a full room and watch players tag: no trails behind fast players, with Steady Picture on and off.
- Scene presets: the map's own light must match the hour, and Natural must bring back the clock and your sky.
- Day & Night: step the clock through a whole day, hold the time, start rain, and switch to a painted sky and back.
- Depth Of Field in Freecam, Web, Path and first person: the middle of the view stays sharp. Orbiting a player keeps that player sharp.
- Fires, candles and other cut-out pictures: no box around them.
- Look at walls and trees from across the map: no bright patch where the sharp cover map ends.
- Push the camera into trees, walls and players: the light must not change.
- Own Light in every map, indoors and out: no hard line where a roof begins, and lamps keep their colour.
- World Shadows with Own Light at 0: they should not look doubled.
- Lamp Light at 1: lava players, campfires and glowing props light the ground around them, by day and by night.
- Switch skies, load another map and pick **Game Sky**: the game's own sky must come back.
