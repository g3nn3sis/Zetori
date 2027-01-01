// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.Sky
{
    internal sealed class SkySettings
    {
        internal const string DefaultName = "Midnight Aurora";

        private const string Section = "Sky";

        internal SkySettings(ConfigFile config)
        {
            Mode = config.Bind(Section, "Mode", SkyMode.DayAndNight, "Game keeps Gorilla Tag's own sky, Chosen shows the sky you picked, DayAndNight moves a real sun, moon and stars with the game's clock.");
            Name = config.Bind(Section, "Name", DefaultName, "The sky shown when Mode is Chosen.");
            HoldTime = config.Bind(Section, "Hold Time", false, "Keep Day & Night at the hour you set instead of following the game's clock. Match World Light sets the map to the same hour, on your screen only.");
            Hour = Range(config, "Hour", 12f, 0f, 24f, "The hour Day & Night shows while Hold Time is on. The sun rises at 6 and sets at 18.");
            Moon = config.Bind(Section, "Moon", MoonChoice.Changing, "Changing gives every night its own moon phase, and some nights none. The others keep one moon.");
            OwnSky = config.Bind(Section, "Own Sky", string.Empty, "The sky you had before picking a ZFX preset with its own sky. Cozy, Natural and Clear View bring it back.");
            MatchLight = config.Bind(Section, "Match World Light", true, "Set the map's own lighting to suit the sky you pick, and hold the time there. Also sets the map to the hour Day & Night is held at. On your screen only.");
            Brightness = Range(config, "Brightness", 1f, 0.2f, 2f, "How bright the sky is.");
            Saturation = Range(config, "Saturation", 1f, 0f, 1.6f, "Strength of the sky's colours.");
            Rotation = Range(config, "Rotation", 0f, 0f, 360f, "Turns the sky, to put its sun or moon where you want it.");
            Spin = Range(config, "Spin", 0f, -30f, 30f, "Keeps turning a painted sky, in degrees per minute. Day & Night turns with the clock instead.");
            CloudDrift = Range(config, "Cloud Drift", 1f, 0f, 3f, "How much the clouds move. 0 holds them still.");
            Clouds = Range(config, "Cloud Amount", 1f, 0f, 2.5f, "How cloudy Day & Night gets. Every day has its own weather, this scales it. Held time uses the same weather every day.");
            Stars = Range(config, "Stars", 1f, 0f, 2f, "Brightness of the twinkling and shooting stars in dark skies.");
            Galaxy = Range(config, "Galaxy", 1f, 0f, 3f, "Brightness of the galaxy that spans the Day & Night sky after dark.");
            Haze = Range(config, "Horizon Haze", 1f, 0f, 3f, "Soft haze where the sky meets the map.");
            Mountains = Range(config, "Mountains", 1f, 0f, 1.5f, "How tall the snowy mountains on the Day & Night horizon are. 0 removes them.");
        }

        internal ConfigEntry<SkyMode> Mode { get; }

        internal ConfigEntry<string> Name { get; }

        internal ConfigEntry<bool> HoldTime { get; }

        internal ConfigEntry<float> Hour { get; }

        internal ConfigEntry<MoonChoice> Moon { get; }

        internal ConfigEntry<string> OwnSky { get; }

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

        internal ConfigEntry<float> Mountains { get; }

        internal ConfigEntryBase[] All => new ConfigEntryBase[] { Mode, Name, HoldTime, Hour, Moon, OwnSky, MatchLight, Brightness, Saturation, Rotation, Spin, CloudDrift, Clouds, Stars, Galaxy, Haze, Mountains };

        internal void Use(SkyScene? scene)
        {
            if (scene is SkyScene wanted)
            {
                if (OwnSky.Value.Length == 0) OwnSky.Value = Scene.Serialize();
                Write(wanted);
                return;
            }
            if (OwnSky.Value.Length == 0) return;
            if (SkyScene.TryParse(OwnSky.Value, out SkyScene own)) Write(own);
            OwnSky.Value = string.Empty;
        }

        internal void Move(SkyScene? scene)
        {
            if (scene is SkyScene wanted) Write(wanted);
        }

        internal SkyScene Scene =>
            new SkyScene(Mode.Value, HoldTime.Value, Hour.Value, Moon.Value, Clouds.Value, CloudDrift.Value, Stars.Value, Galaxy.Value, Haze.Value, Brightness.Value, Saturation.Value);

        private void Write(SkyScene scene)
        {
            Hour.Value = scene.Hour;
            HoldTime.Value = scene.HoldTime;
            Moon.Value = scene.Moon;
            Clouds.Value = scene.Clouds;
            CloudDrift.Value = scene.CloudDrift;
            Stars.Value = scene.Stars;
            Galaxy.Value = scene.Galaxy;
            Haze.Value = scene.Haze;
            Brightness.Value = scene.Brightness;
            Saturation.Value = scene.Saturation;
            Mode.Value = scene.Mode;
        }

        private static ConfigEntry<float> Range(ConfigFile config, string key, float value, float minimum, float maximum, string description) =>
            config.Bind(Section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(minimum, maximum)));
    }
}
