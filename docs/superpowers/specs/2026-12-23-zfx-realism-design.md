# ZFX realism and the live sky design

## Intent

Casts should look like a modern game at any hour, instead of a set of filters. The limit is the game:
its models, textures and baked map light stay. ZFX improves the light, the air and the sky.

## Decisions

1. **Presets.** Natural takes the slider values of the owner's saved Natural look. Quality settings stay
   as they are. Clear View stays and looks the same as before. The other ten presets go.
2. **Day & Night is calculated live.** The sun crosses the sky with the game clock: blue at midday, gold
   and orange toward dusk, orange again before full light. Each night has its own stars, a slowly turning
   galaxy band and a moon on some nights, with changing phases. Clouds drift and take the sun's colour.
   The paintings stay as skies to pick. The morning, day, evening and night choices go.
3. **New ZFX effects:** long sun and moon shadows, cloud shadows, glowing leaves, surface detail, eye
   adjustment, distance haze, steadier edges and dust in sunbeams.

## Rules

- Players keep their colours: no leaf glow or surface detail on them.
- Clear View turns every new effect off. Each effect has its own control.
- Existing config sections and keys are never renamed. Someone on the untouched old Natural moves to the
  new one. Anyone who changed sliders keeps them.
- Both eyes match. Quality levels and Keep Frame Rate scale the cost.
- Drawn on this screen only. Nothing is sent to the room.

## Approaches

| Approach | Trade-off |
| --- | --- |
| Calculate the sky in shaders and bake its slow parts into small textures (chosen) | A sun that moves, new nights and clouds for a small, steady cost. Needs tuning by eye. |
| Blend more paintings | Easy, but the sun is painted in one spot and cannot move. |
| Photo skies through the day | Realistic stills, but fixed clouds and a much larger download. |

## Left to the builder

Shader techniques, buffer sizes, tuning values and control names. Rain, snow and lava stages from
`2026-12-23-zfx-live-effects-design.md` come after this.
