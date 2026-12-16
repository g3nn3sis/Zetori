# Sound packs

Open **Soundboard → Sound Packs** on desktop or in VR. Choose **Zetori Arcade** to try the built-in sounds, then select an effect and tap **Preview**. Playback stays on your PC. The soundboard's microphone controls are separate.

Choose **Original sounds** to restore the game's audio and Zetori's original interface tones. Changing packs or reloading stops a preview.

## Make or share a pack

1. Choose **Open Folder**. This opens `Zetori\SoundPacks` inside your Gorilla Tag installation.
2. Create a folder named after your pack, such as `Soft Drums`. The names `Original sounds` and `Zetori Arcade` are reserved.
3. Put your own WAV, OGG Vorbis or MP3 files directly in the new folder. For example, `Soft Drums\Tap.wav` changes hand taps. Each file can be up to 8 MiB.
4. Choose **Reload Packs**, then pick the folder in **Local sound pack**. Use **Reload Packs** after editing its files.

To share a pack, zip the folder with the audio you have permission to share. The recipient extracts it under `SoundPacks` before reloading.

| Filename stem | When it plays |
| --- | --- |
| `Tap` | Hand taps on surfaces |
| `Footstep` | Downward hand contacts during movement. Overrides `Tap` on contact. |
| `Tag` | The standard tag sound |
| `RoundEnd` | The infection round-end sound |
| `RoundStart` | The first tag cue within 30 seconds of an infection round-end cue in the same room. Falls back to `Tag`. |
| `Interface` | Zetori panel interactions. The interface sound toggle and volume still apply. |
| `Rain` | Looping rain sources controlled by the weather system |
| `Lava` | Looping surface sounds on the rising volcano lava |

Keep effects to five seconds or less. Rain and lava loops can be up to one minute. All effects are optional. If a file is missing or unreadable, the original sound or its fallback plays. For duplicate formats, Zetori selects WAV first, then OGG, then MP3. Check the BepInEx log if a file is skipped.
