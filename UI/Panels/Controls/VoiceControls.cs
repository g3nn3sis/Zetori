// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Speech;

namespace Zetori.UI.Panels.Controls
{
    internal static class VoiceControls
    {
        private const string DefaultVoice = "Default";
        private const float PitchScale = 1f;
        private const float PitchStep = 0.05f;

        private static readonly string[] EffectNames = EnumNames.All<VoiceEffect>().Select(effect => EnumNames.Spaced(effect)).ToArray();

        private static IReadOnlyList<InstalledVoice>? listedVoices;
        private static string[] voiceNames = Array.Empty<string>();

        internal static void Draw(IPanelSurface panel, ConfigEntry<string> voice, ConfigEntry<int> rate, ConfigEntry<float> pitch,
            ConfigEntry<VoiceEffect> effect, ConfigEntry<float> volume)
        {
            DrawVoice(panel, voice);
            SettingSliders.Whole(panel, "Voice Rate", rate);
            SettingSliders.Stepped(panel, "Voice Pitch", pitch, PitchScale, PitchStep, "F2", string.Empty);
            DrawEffect(panel, effect);
            RangeSlider.Draw(panel, "Volume", volume, "P0", string.Empty);
        }

        private static void DrawVoice(IPanelSurface panel, ConfigEntry<string> voice)
        {
            IReadOnlyList<InstalledVoice> voices = VoiceCatalog.Voices;
            string[] names = VoiceNames(voices);
            int current = IndexOf(voices, voice.Value) + 1;
            int chosen = panel.Choice("Voice", current, names);
            panel.Hint(voice);
            if (chosen != current && chosen >= 0 && chosen < names.Length) voice.Value = chosen == 0 ? string.Empty : voices[chosen - 1].Name;
        }

        private static void DrawEffect(IPanelSurface panel, ConfigEntry<VoiceEffect> effect)
        {
            IReadOnlyList<VoiceEffect> effects = EnumNames.All<VoiceEffect>();
            int current = IndexOf(effects, effect.Value);
            int chosen = panel.Choice("Voice Effect", current, EffectNames);
            panel.Hint(effect);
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
