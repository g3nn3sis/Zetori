// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.Sky
{
    internal sealed class SkySettings
    {
        private const string Section = "Sky";

        internal SkySettings(ConfigFile config)
        {
            Mode = config.Bind(Section, "Mode", SkyMode.DayAndNight, "Game keeps Gorilla Tag's own sky, Chosen shows the sky you picked, DayAndNight moves a real sun, moon and stars with the game's clock.");
            Name = config.Bind(Section, "Name", SkyCatalog.DefaultName, "The sky shown when Mode is Chosen.");
            MatchLight = config.Bind(Section, "Match World Light", true, "Set the map's own lighting to suit the sky you pick, and hold the time there. On your screen only.");
            Brightness = Range(config, "Brightness", 1f, 0.2f, 2f, "How bright the sky is.");
            Saturation = Range(config, "Saturation", 1f, 0f, 1.6f, "Strength of the sky's colours.");
            Rotation = Range(config, "Rotation", 0f, 0f, 360f, "Turns the sky, to put its sun or moon where you want it.");
            Spin = Range(config, "Spin", 0f, -30f, 30f, "Keeps turning a painted sky, in degrees per minute. Day & Night turns with the clock instead.");
            CloudDrift = Range(config, "Cloud Drift", 1f, 0f, 3f, "How much the clouds move. 0 holds them still.");
            Clouds = Range(config, "Cloud Amount", 1f, 0f, 1.6f, "How cloudy Day & Night gets. Every day has its own weather, this scales it.");
            Stars = Range(config, "Stars", 1f, 0f, 2f, "Brightness of the twinkling and shooting stars in dark skies.");
            Galaxy = Range(config, "Galaxy", 1f, 0f, 3f, "Brightness of the galaxy that spans the Day & Night sky after dark.");
            Haze = Range(config, "Horizon Haze", 1f, 0f, 3f, "Soft haze where the sky meets the map.");
        }

        internal ConfigEntry<SkyMode> Mode { get; }

        internal ConfigEntry<string> Name { get; }

        internal ConfigEntry<bool> MatchLight { get; }

        internal ConfigEntry<float> Brightness { get; }

        internal ConfigEntry<float> Saturation { get; }

        internal ConfigEntry<float> Rotation { get; }

        internal ConfigEntry<float> Spin { get; }

        internal ConfigEntry<float> CloudDrift { get; }

        internal ConfigEntry<float> Clouds { get; }

        internal ConfigEntry<float> Stars { get; }

        internal ConfigEntry<float> Galaxy { get; }

        internal ConfigEntry<float> Haze { get; }

        internal ConfigEntryBase[] All => new ConfigEntryBase[] { Mode, Name, MatchLight, Brightness, Saturation, Rotation, Spin, CloudDrift, Clouds, Stars, Galaxy, Haze };

        private static ConfigEntry<float> Range(ConfigFile config, string key, float value, float minimum, float maximum, string description) =>
            config.Bind(Section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(minimum, maximum)));
    }
}
