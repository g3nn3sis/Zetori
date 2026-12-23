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
            Mode = config.Bind(Section, "Mode", SkyMode.DayAndNight, "Game keeps Gorilla Tag's own sky, Chosen shows the sky you picked, DayAndNight changes the sky with the game's time of day.");
            Name = config.Bind(Section, "Name", SkyCatalog.Night, "The sky shown when Mode is Chosen.");
            Morning = config.Bind(Section, "Morning Sky", SkyCatalog.Morning, "The sky for mornings when the sky follows the time of day.");
            Day = config.Bind(Section, "Day Sky", SkyCatalog.Day, "The sky for daytime when the sky follows the time of day.");
            Evening = config.Bind(Section, "Evening Sky", SkyCatalog.Evening, "The sky for evenings when the sky follows the time of day.");
            Night = config.Bind(Section, "Night Sky", SkyCatalog.Night, "The sky for nights when the sky follows the time of day.");
            MatchLight = config.Bind(Section, "Match World Light", true, "Set the map's own lighting to suit the sky you pick, and hold the time there. On your screen only.");
            Brightness = Range(config, "Brightness", 1f, 0.2f, 2f, "How bright the sky is.");
            Saturation = Range(config, "Saturation", 1f, 0f, 1.6f, "Strength of the sky's colours.");
            Rotation = Range(config, "Rotation", 0f, 0f, 360f, "Turns the sky, to put its sun or moon where you want it.");
            Spin = Range(config, "Spin", 0f, -30f, 30f, "Keeps turning the sky, in degrees per minute.");
            CloudDrift = Range(config, "Cloud Drift", 1f, 0f, 3f, "How much the clouds move. 0 holds them still.");
            Stars = Range(config, "Stars", 1f, 0f, 2f, "Brightness of the twinkling and shooting stars in dark skies.");
            Haze = Range(config, "Horizon Haze", 1f, 0f, 3f, "Soft haze where the sky meets the map.");
        }

        internal ConfigEntry<SkyMode> Mode { get; }

        internal ConfigEntry<string> Name { get; }

        internal ConfigEntry<string> Morning { get; }

        internal ConfigEntry<string> Day { get; }

        internal ConfigEntry<string> Evening { get; }

        internal ConfigEntry<string> Night { get; }

        internal ConfigEntry<bool> MatchLight { get; }

        internal ConfigEntry<float> Brightness { get; }

        internal ConfigEntry<float> Saturation { get; }

        internal ConfigEntry<float> Rotation { get; }

        internal ConfigEntry<float> Spin { get; }

        internal ConfigEntry<float> CloudDrift { get; }

        internal ConfigEntry<float> Stars { get; }

        internal ConfigEntry<float> Haze { get; }

        internal ConfigEntryBase[] All => new ConfigEntryBase[] { Mode, Name, Morning, Day, Evening, Night, MatchLight, Brightness, Saturation, Rotation, Spin, CloudDrift, Stars, Haze };

        internal ConfigEntry<string> For(SkyMoment moment) => moment switch
        {
            SkyMoment.Morning => Morning,
            SkyMoment.Day => Day,
            SkyMoment.Evening => Evening,
            _ => Night
        };

        private static ConfigEntry<float> Range(ConfigFile config, string key, float value, float minimum, float maximum, string description) =>
            config.Bind(Section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(minimum, maximum)));
    }
}
