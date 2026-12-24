// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.GameCamera.Transitions
{
    internal sealed class TransitionSettings
    {
        internal const float MinimumDuration = 0.1f;
        internal const float MaximumDuration = 5f;
        internal const float MaximumSmoothing = 1f;
        internal const float MinimumWallDistance = 0.05f;
        internal const float MaximumWallDistance = 0.6f;
        internal const float MinimumReturnTime = 0.05f;
        internal const float MaximumReturnTime = 2f;
        private const string Section = "Transitions";

        internal TransitionSettings(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", false, "Blend the camera when the view changes: another player, mode, web spot or saved position.");
            Style = config.Bind(Section, "Style", TransitionStyle.EaseInOut, "Cut, Linear, EaseIn, EaseOut, EaseInOut, Smooth or Fade to black.");
            Duration = Range(config, "Duration", 0.75f, MinimumDuration, MaximumDuration, "Seconds a transition takes.");
            PositionSmoothing = Range(config, "Position Smoothing", 0f, 0f, MaximumSmoothing, "Extra lag on where the camera is, in seconds. 0 adds none.");
            RotationSmoothing = Range(config, "Rotation Smoothing", 0f, 0f, MaximumSmoothing, "Extra lag on where the camera looks, in seconds. 0 adds none.");
            ZoomSmoothing = Range(config, "Zoom Smoothing", 0f, 0f, MaximumSmoothing, "Extra lag on field of view changes, in seconds. 0 adds none.");
            AvoidWalls = config.Bind(Section, "Avoid Walls", false, "Pull an orbiting camera in front of walls between it and the player.");
            WallDistance = Range(config, "Wall Distance", 0.15f, MinimumWallDistance, MaximumWallDistance, "Metres the camera keeps from a wall.");
            ReturnTime = Range(config, "Return Time", 0.4f, MinimumReturnTime, MaximumReturnTime, "Seconds to ease back out once the wall is gone.");
        }

        internal ConfigEntry<bool> Enabled { get; }

        internal ConfigEntry<TransitionStyle> Style { get; }

        internal ConfigEntry<float> Duration { get; }

        internal ConfigEntry<float> PositionSmoothing { get; }

        internal ConfigEntry<float> RotationSmoothing { get; }

        internal ConfigEntry<float> ZoomSmoothing { get; }

        internal ConfigEntry<bool> AvoidWalls { get; }

        internal ConfigEntry<float> WallDistance { get; }

        internal ConfigEntry<float> ReturnTime { get; }

        private static ConfigEntry<float> Range(ConfigFile config, string key, float value, float minimum, float maximum, string description) =>
            config.Bind(Section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(minimum, maximum)));
    }
}
