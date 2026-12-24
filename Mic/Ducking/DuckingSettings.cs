// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine.InputSystem;

namespace Zetori.Mic.Ducking
{
    internal sealed class DuckingSettings
    {
        private const string Section = "Ducking";

        internal DuckingSettings(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", false, "Turn other audio down while you speak.");
            Preset = config.Bind(Section, "Preset", DuckingPreset.Standard, "Gentle, Standard, Strong or Custom.");
            Threshold = Range(config, "Threshold", -36f, -80f, 0f, "Custom: how loud your mic has to be to count as speech, in decibels.");
            Hysteresis = Range(config, "Hysteresis", 6f, 0f, 24f, "Custom: how far below the threshold your voice may fall and still count.");
            Reduction = Range(config, "Reduction", 12f, 0f, 60f, "Custom: how much quieter the ducked audio gets, in decibels.");
            Attack = Range(config, "Attack", 0.05f, 0f, 2f, "Custom: seconds to turn down.");
            Hold = Range(config, "Hold", 0.35f, 0f, 5f, "Custom: seconds to stay down after you stop.");
            Release = Range(config, "Release", 0.5f, 0f, 5f, "Custom: seconds to come back up.");
            Soundboard = config.Bind(Section, "Duck Soundboard", true, "Turn soundboard sounds down while you speak.");
            Replay = config.Bind(Section, "Duck Replay", true, "Turn replay voices and sounds down while you speak.");
            Device = config.Bind(Section, "Microphone", string.Empty, "Microphone to listen to for speech. Empty uses what the game's voice chat sends.");
            ToggleKey = config.Bind(Section, "Toggle Key", Key.None, "Turn ducking on or off.");
        }

        internal ConfigEntry<bool> Enabled { get; }

        internal ConfigEntry<DuckingPreset> Preset { get; }

        internal ConfigEntry<float> Threshold { get; }

        internal ConfigEntry<float> Hysteresis { get; }

        internal ConfigEntry<float> Reduction { get; }

        internal ConfigEntry<float> Attack { get; }

        internal ConfigEntry<float> Hold { get; }

        internal ConfigEntry<float> Release { get; }

        internal ConfigEntry<bool> Soundboard { get; }

        internal ConfigEntry<bool> Replay { get; }

        internal ConfigEntry<string> Device { get; }

        internal ConfigEntry<Key> ToggleKey { get; }

        internal DuckingProfile Profile => DuckingPresets.For(
            Preset.Value,
            new DuckingProfile(Threshold.Value, Hysteresis.Value, Reduction.Value, Attack.Value, Hold.Value, Release.Value));

        private static ConfigEntry<float> Range(ConfigFile config, string key, float value, float minimum, float maximum, string description) =>
            config.Bind(Section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(minimum, maximum)));
    }
}
