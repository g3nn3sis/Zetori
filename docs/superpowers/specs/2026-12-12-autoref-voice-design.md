# AutoRef voice choice and tuning

## Intent

Let the referee's voice be chosen and shaped by whoever runs the match. With nothing changed,
AutoRef must sound exactly as it does today.

## Goals

- Pick any installed Windows voice; "Default" keeps today's selection (first English male voice,
  preferring en-US) and is the initial setting.
- Set the voice's pitch.
- Apply an optional effect: None (initial), Megaphone or Radio.
- Keep Rate, Volume and Test Voice as they are.

## Non-goals

Online or neural voices, desktop (SAPI) voices, different voices per kind of call, translating lines.

## Approaches

- Installed Windows voices through the speech engine AutoRef already uses: small, offline, one
  path. **Chosen.**
- Also the older desktop (SAPI) voices: a few more voices, but a second speech path to maintain.
- Online neural voices: far more natural, but need a service and key or a large download, and
  delay the calls.

## Design

- New settings in the `AutoRef` section: `Voice` (voice name, empty means Default), `Voice Pitch`
  (normal by default) and `Voice Effect`. All three are saved in presets and reset with the rules
  panel.
- Controls sit in the AutoRef rules panel next to Voice Rate, on desktop and in game. The Voice
  drop-down lists Default and then every installed voice with its language, including
  non-English ones.
- A saved voice that is not installed falls back to Default. A voice that does not support pitch
  still speaks.
- Effects are applied to the rendered audio before the room hears it, without clipping.
- A change applies from the next line; lines already prepared are prepared again with the new
  voice.

## Left to the builder

The pitch range, the effect filters, how and when the installed voice list is read, and type and
file names.
