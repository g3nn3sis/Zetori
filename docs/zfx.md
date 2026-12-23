# ZFX and skies

ZFX is Zetori's shader engine. It adds its own passes to the game's render pipeline, after the
world is drawn and before the panels and overlays.

## Using it

- **Preset** picks a finished look. Every slider then holds that preset's values, so you can change
  one thing and keep the rest. **Restart From Preset** undoes your changes.
- The **Look Presets** panel, under ZFX and Skies, saves every ZFX and Skies setting under a name.
  Looks are files in `Zetori\Looks\`, so you can share them by copying one there. They are separate from
  the main presets, which neither save nor change ZFX and Skies. The look you last saved or loaded stays
  after a restart, even with Autosave off.
- **Strength** blends between the plain game and the full look.
- **Quality** sets how many rays and steps are used, separately for the game window and the headset.
  With **Keep Frame Rate** on, ZFX steps down when the game falls behind and back up when there is room.
- **Clear View** turns off everything that costs time or hides players. Use it for ranked play.
- Vignette, colour fringe, depth of field and motion blur never run in the headset.

## What the ray tracing is

Gorilla Tag runs on Direct3D 11, which has no hardware ray tracing. ZFX traces rays in the shader
against the depth of the picture instead. Rays can only hit what the camera sees: something off
screen or behind another object casts no shadow, bounces no light and is missing from reflections.
Reflections fall back to the sky there.

| Effect | How it works |
| --- | --- |
| Ambient Shadows, Bounce Light | Rays over the hemisphere of each surface, gathered over several frames and denoised |
| Sun Shadows | Rays toward the sun or moon of the current sky |
| Live Rays | Drifting shafts of sun or moon light, cut by the trees and roofs around you. `0` turns them off |
| Reflections, Puddles | One mirror ray per pixel, spread by roughness, with a sky fallback |
| Sky Light | The current sky's colours light the map |
| Colour | A lookup table baked on a worker thread when a slider changes |

Live Rays also draw a cover map: the world within 32 m, seen from the sun, players left out. It is
redrawn when you move, the light turns, the map changes, or every few seconds. It is centred on the camera on the game
window, so a headset player far from that camera gets shafts that trees and roofs do not cut.

Gorilla Tag's materials carry no gloss information, so ZFX decides what shines from the direction a
surface faces. Surfaces that write no depth, such as some glass and water, are treated as what is behind them.

## Skies

Zetori draws its sky on the game's own sky meshes, so it works in every map that has one. **Match
World Light** also sets the map's baked lighting to suit the sky, on your screen only.

To add your own, drop a JPG or PNG panorama that is twice as wide as it is tall into `Zetori\Skies\`.

### Adding a built-in sky

1. Prepare the image: `python Tools/Skies/prepare.py source.png Resources/Skies/name.jpg`. This closes
   the seam, smooths the poles and writes `Resources/Skies/Thumbs/name.jpg`. It needs Pillow and NumPy.
   Add `--sun longitude height radius` to redraw a sun that came out oval, and `--soft` for a sky of
   light without hard edges.
2. Add an entry to `Sky/SkyCatalog.cs`. `SunLongitude` is the sun's place across the image from 0 to 1,
   `SunHeight` its angle above the horizon in degrees.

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

`Zfx/Rendering/ZfxStep.cs` lists the passes in the order they appear in `Zfx.shader`. Keep both in step.
Headset rendering is single-pass instanced: textures use the `_X` macros and the `ZFX_STEREO` and
`ZETORI_STEREO` keywords, because Unity strips its own stereo variants from a project without XR.

## In-game checks

- Game window and headset: load each preset in Forest at noon and at night, then in Caves, Canyons, Clouds and Beach.
- Headset: check both eyes match, and that the panel, tablet and hands stay readable.
- Live Rays in Forest, Canyons and Caves, both eyes, and during a replay.
- Join a full room and watch players tag: no trails behind fast players.
- Switch skies, load another map and pick **Game Sky**: the game's own sky must come back.
