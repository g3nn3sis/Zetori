// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Speech;

namespace Zetori.UI.Sections.Controls
{
    internal static class VoiceControls
    {
        private const string DefaultVoice = "Default";
        private const float PitchScale = 1f;
        private const float PitchStep = 0.05f;

        private static readonly string[] EffectNames = EnumNames.All<VoiceEffect>().Select(effect => EnumNames.Spaced(effect)).ToArray();

        private static IReadOnlyList<InstalledVoice>? listedVoices;
        private static string[] voiceNames = Array.Empty<string>();

        internal static void Draw(IControlSurface surface, ConfigEntry<string> voice, ConfigEntry<int> rate, ConfigEntry<float> pitch,
            ConfigEntry<VoiceEffect> effect, ConfigEntry<float> volume)
        {
            DrawVoice(surface, voice);
            SettingSliders.Whole(surface, "Voice Rate", rate);
            SettingSliders.Stepped(surface, "Voice Pitch", pitch, PitchScale, PitchStep, "F2", string.Empty);
            DrawEffect(surface, effect);
            RangeSlider.Draw(surface, "Volume", volume, "P0", string.Empty);
        }

        private static void DrawVoice(IControlSurface surface, ConfigEntry<string> voice)
        {
            IReadOnlyList<InstalledVoice> voices = VoiceCatalog.Voices;
            string[] names = VoiceNames(voices);
            int current = IndexOf(voices, voice.Value) + 1;
            int chosen = surface.Choice("Voice", current, names);
            surface.Hint(voice);
            if (chosen != current && chosen >= 0 && chosen < names.Length) voice.Value = chosen == 0 ? string.Empty : voices[chosen - 1].Name;
        }

        private static void DrawEffect(IControlSurface surface, ConfigEntry<VoiceEffect> effect)
        {
            IReadOnlyList<VoiceEffect> effects = EnumNames.All<VoiceEffect>();
            int current = IndexOf(effects, effect.Value);
            int chosen = surface.Choice("Voice Effect", current, EffectNames);
            surface.Hint(effect);
            if (chosen != current && chosen >= 0 && chosen < effects.Count) effect.Value = effects[chosen];
        }

        private static string[] VoiceNames(IReadOnlyList<InstalledVoice> voices)
        {
            if (ReferenceEquals(voices, listedVoices)) return voiceNames;
            listedVoices = voices;
            voiceNames = new[] { DefaultVoice }.Concat(voices.Select(voice => $"{voice.Name} ({voice.Language})")).ToArray();
            return voiceNames;
        }

        private static int IndexOf(IReadOnlyList<InstalledVoice> voices, string name)
        {
            for (int i = 0; i < voices.Count; i++)
                if (string.Equals(voices[i].Name, name, StringComparison.Ordinal)) return i;
            return -1;
        }

        private static int IndexOf(IReadOnlyList<VoiceEffect> effects, VoiceEffect effect)
        {
            for (int i = 0; i < effects.Count; i++)
                if (effects[i] == effect) return i;
            return -1;
        }
    }
}
