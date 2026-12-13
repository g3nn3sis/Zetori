# Voice and Soundboard panels

## Intent

Let the person running Zetori speak typed text and play sound files to the room through their
player's microphone, and keep talking while they play.

## Goals

- A `Voice` panel: text, Say, Talk, Stop, and the voice, rate, pitch, effect and volume choices
  AutoRef has, saved separately from the referee's.
- Talk mutes the user to the room, records up to 20 seconds and turns it into text in the box.
  Nothing is spoken until Say, as with AutoRef.
- A `Soundboard` panel: Add Sound (copies a WAV, MP3 or OGG into `Zetori\Soundboard`), one button
  per file with a delete button beside it, Stop and volume. Files placed in the folder by hand appear within about a second.
- Speech and sounds mix over the live voice and over each other.
- A `Hear Myself` switch on each panel, on by default.
- A `Loop` switch on each panel, off by default, that repeats the sound or the spoken text until
  Stop. Turning it off lets the current pass finish.
- Both panels work on the desktop and in game.

## Non-goals

Key binds per sound, renaming sounds from the panel.

## Privacy rule

Playing something must never open the live microphone on its own. While Zetori holds the mic open
for speech or a sound, the live input is silenced unless the user's own setting is All Chat or they
are holding a push-to-talk key or controller button. The silencing lasts until the recorder has
stopped transmitting, not merely until the sound ends. The game's voice chat off switch and
moderation mute keep working, because nothing overrides the recorder's transmit flag.

## Approaches

- Replace the microphone input while playing, as AutoRef does: small and proven, but the user is
  muted while anything plays.
- Mix into the microphone's voice stream before the game's processing: the user can talk over
  sounds; a new audio path that can only be checked in game. **Chosen.**

## Design

- A processor added in front of the local voice's processing chain adds the playing audio to each
  microphone frame, resampled to the capture rate and clipped to range.
- It is attached to every microphone voice as it is created, so a room change or device change
  neither drops the sound nor leaks a frame.
- Voice detection is switched off while something plays, so quiet passages are not cut, and put
  back afterwards.
- AutoRef has priority while it is speaking or listening: speech and sounds stop, and cannot
  start until it is done. Between its calls in a match they play into AutoRef's own voice feed,
  which is never silenced because it is not the live microphone.
- Outside a room, or with voice chat off, only the user hears it and the panel says so.
- The mixing and silencing rules have no Unity types and are unit tested.
