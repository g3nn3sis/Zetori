# AutoRef Voice Choice and Tuning Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Choose AutoRef's Windows voice, pitch and effect, sounding exactly as today by default.

**Architecture:** A `VoiceStyle` value (voice, rate, pitch, effect) replaces the bare rate as the render and cache key. Voice and pitch go into the PowerShell render script; the effect is applied to the rendered samples. The installed voices are listed once by a second PowerShell script.

**Tech Stack:** C# net48, BepInEx config, Windows.Media.SpeechSynthesis via PowerShell, xunit.

**Spec:** `docs/superpowers/specs/2026-12-12-autoref-voice-design.md`

## Global Constraints

- Follow `CLAUDE.md`: license header on new files, no comments, one type per file, warnings-as-errors, nullable on.
- Defaults (`Voice` empty, pitch 1, effect None) must produce a render script and samples identical to today's.
- Never rename existing config keys or `PanelId` members.
- **Do not commit code.** The working tree already holds unrelated uncommitted work in several of these files. Do not revert or reformat it.
- Verify with `dotnet build Zetori.csproj -c Release` and `dotnet test Tests/Zetori.Tests -c Release`. Never pass `-p:UploadRemoteAssets=false`.

## Review Focus

- A voice name from a shared preset containing quotes or PowerShell syntax: treated as a literal name.
- A saved voice that is not installed: the default voice speaks.
- A Windows voice engine without `AudioPitch`: the line still speaks.
- A silent or empty rendered line with an effect: no crash, no NaN, no added noise.
- A voice listing that fails or returns junk: the drop-down shows only Default.

---

### Task 1: Voice style, effects and render script

**Files:**
- Create: `AutoRef/Rules/VoiceEffect.cs`, `AutoRef/Rules/VoiceStyle.cs`, `AutoRef/Speech/VoiceEffects.cs`
- Modify: `AutoRef/Speech/SpeechScript.cs`, `Tests/Zetori.Tests/Zetori.Tests.csproj`
- Test: `Tests/Zetori.Tests/AutoRef/Speech/VoiceEffectsTests.cs`, `SpeechScriptTests.cs`

**Interfaces (produces):**
- `enum VoiceEffect { None, Megaphone, Radio }` in `Zetori.AutoRef.Rules`
- `readonly struct VoiceStyle : IEquatable<VoiceStyle>` in `Zetori.AutoRef.Rules`: `VoiceStyle(string voice, int rate, float pitch, VoiceEffect effect)`, properties `Voice`, `Rate`, `Pitch`, `Effect`, operators `==` and `!=`
- `static void VoiceEffects.Apply(float[] samples, int sampleRate, VoiceEffect effect)`
- `static string SpeechScript.Build(string textPath, string wavPath, VoiceStyle style)`, `const float MinimumPitch = 0.5f`, `MaximumPitch = 1.5f`

- [ ] **Step 1: Write the failing tests**
  - `VoiceEffectsTests`, on a 16 kHz mix of 60 Hz and 1 kHz tones:
    - `NoneLeavesSamplesUntouched`: array equals its copy.
    - `EffectChangesTheSoundWithoutGettingLouder` (Megaphone, Radio): same length, differs, all finite, peak <= input peak + 1e-6.
    - `EffectCutsTheLowTone` (both): for a 60 Hz and a 1 kHz tone of equal amplitude processed separately, the ratio of output RMS to input RMS is lower for 60 Hz.
    - `EffectKeepsSilenceSilent` (both): all zeros stay zeros; an empty array does not throw.
  - `SpeechScriptTests` (move the existing ones to the new signature):
    - `DefaultStyleAddsNoVoiceOrPitch`: contains no `DisplayName` and no `AudioPitch`.
    - `ChosenVoiceIsQuotedLiterally`: voice `a'; Remove-Item x; '` appears as `$_.DisplayName -eq 'a''; Remove-Item x; '''`, followed by `if ($chosen) { $synthesizer.Voice = $chosen }`; the male selection is still present.
    - `PitchIsSetOnlyWhereSupported`: pitch 1.2 gives `try { $synthesizer.Options.AudioPitch = 1.2 } catch { }`.
    - `ClampsPitch`: 9 gives `AudioPitch = 1.5`, -1 gives `AudioPitch = 0.5`, NaN gives no `AudioPitch`.
- [ ] **Step 2: Add the two `Compile Include` lines the tests need** (`VoiceEffects.cs`; `Rules/**` is already included), run the tests, expect compile failure.
- [ ] **Step 3: Implement.** Script: the chosen voice is looked up after the male default and assigned only if found; emit pitch only when it differs from 1 by more than 0.001, with invariant `0.###` formatting. Effects: one-pole filters with `a = 1 - exp(-2*pi*fc/sampleRate)`, each cascaded twice; return early for `None` or a zero peak; finish by scaling so the peak equals the input peak.
  - Megaphone: band 500-3500 Hz, `tanh` drive 4, a 30 ms slap echo at 0.25 within the same length.
  - Radio: band 300-2700 Hz, `tanh` drive 2, quantize to 64 levels, faint deterministic hiss (fixed-seed, 0.01 of peak).
- [ ] **Step 4: Run the tests, expect pass.**

### Task 2: Voice list

**Files:**
- Create: `AutoRef/Speech/InstalledVoice.cs`, `AutoRef/Speech/VoiceListScript.cs`, `AutoRef/Speech/VoiceCatalog.cs`
- Modify: `Tests/Zetori.Tests/Zetori.Tests.csproj`
- Test: `Tests/Zetori.Tests/AutoRef/Speech/VoiceListScriptTests.cs`

**Interfaces (produces):**
- `sealed class InstalledVoice(string name, string language)` with `Name`, `Language` (ordinary constructor, no record)
- `static string VoiceListScript.Build(string listPath)`: writes `DisplayName<TAB>Language` lines in UTF-8 from `AllVoices`
- `static IReadOnlyList<InstalledVoice> VoiceListScript.Parse(string listing)`
- `static IReadOnlyList<InstalledVoice> VoiceCatalog.Voices` (main thread only; the first read starts a background listing and returns empty until it completes)

- [ ] **Step 1: Write the failing tests**
  - `ScriptListsVoicesToTheQuotedPath`: contains `AllVoices` and `'C:\it''s.txt'` for `C:\it's.txt`.
  - `ParsesNameAndLanguage`: `"Microsoft George\ten-GB\r\nMicrosoft Hazel\ten-GB\r\n"` gives two voices in order.
  - `SkipsJunkAndDuplicates`: blank lines, lines without a tab, empty names and repeated names are dropped; empty input gives an empty list.
- [ ] **Step 2: Add `Compile Include` for `InstalledVoice.cs` and `VoiceListScript.cs`, run, expect compile failure.**
- [ ] **Step 3: Implement.** `VoiceCatalog` runs the script through `SpeechWorkspace.Run` in `Task.Run` (15 s timeout), deletes the temp file, logs failures with `Log.ExceptionOnce` and keeps the empty list without retrying.
- [ ] **Step 4: Run the tests, expect pass.**

### Task 3: Settings, playback and panel

**Files:**
- Create: `UI/Panels/AutoRef/AutoRefVoiceControls.cs`
- Modify: `Base/Config/CasterConfig.cs`, `UI/PanelSettings.cs`, `AutoRef/Rules/IRefereeHost.cs`, `AutoRef/GameRefereeHost.cs`, `AutoRef/Rules/RefereeSession.cs`, `AutoRef/Speech/RefereeVoice.cs`, `AutoRef/Speech/SpeechRenderer.cs`, `UI/Panels/AutoRef/AutoRefRulesPanel.cs`, `README.md` only if it already describes the referee voice
- Test: `Tests/Zetori.Tests/AutoRef/Rules/RefereeSessionTests.cs`

**Interfaces:**
- Consumes: everything Tasks 1 and 2 produce.
- Produces: `CasterConfig.AutoRefVoice` (`string`), `AutoRefVoicePitch` (`float`), `AutoRefVoiceEffect` (`VoiceEffect`); `VoiceStyle IRefereeHost.Voice { get; }` replacing `int VoiceRate`; `Task<RenderedLine?> SpeechRenderer.Render(string text, VoiceStyle style)`

- [ ] **Step 1: Write the failing test.** Replace `VoiceRateChangePreparesTheLinesAgain` with `VoiceChangePreparesTheLinesAgain`, a theory changing one of voice, rate, pitch and effect on the fake host; prepared count doubles. Run, expect compile failure.
- [ ] **Step 2: Bind the settings** next to `Voice Rate`, section `AutoRef`: `Voice` (empty), `Voice Pitch` (1, range 0.5 to 1.5, via `Range`), `Voice Effect` (`None`), each with a one-sentence description. Add all three to `PanelSettings` for `AutoRefRules`.
- [ ] **Step 3: Thread `VoiceStyle` through.** `GameRefereeHost.Voice` builds it from config; `RefereeSession` compares it with `preparedVoice`; `RefereeVoice` keys cache, pending and preparing renders on `(string Text, VoiceStyle Style)` with one private `CurrentStyle` property (it can build from the same config values through a shared `internal static VoiceStyle Current` on `RefereeVoice`, which `GameRefereeHost` uses). `SpeechRenderer` calls `VoiceEffects.Apply` after `VoiceLoudness.Boost`.
- [ ] **Step 4: Panel.** `AutoRefVoiceControls.Draw(IPanelSurface)` takes over the Voice Rate, Volume and Test Voice rows and adds, in order: Voice (`panel.Choice`, options `Default` then `Name (Language)`, rebuilt only when the list instance changes; a saved voice not in the list shows Default and is not overwritten), Voice Rate, Voice Pitch (`AutoRefControls.Stepped`, scale 1, step 0.05, format `F2`), Voice Effect (`panel.Choice`), Volume, Test Voice. Each control gets `panel.Hint(entry)`.
- [ ] **Step 5: Build and test, expect zero warnings and all tests passing.**
