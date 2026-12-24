// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine.InputSystem;
using Zetori.GameCamera.Transitions;

namespace Zetori.GameCamera.Framing
{
    internal sealed class LetterboxSettings
    {
        internal const float MaximumDuration = 3f;
        private const string Section = "Letterbox";

        internal LetterboxSettings(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", false, "Cinematic bars at the top and bottom of the picture.");
            Shape = config.Bind(Section, "Shape", LetterboxShape.Ratio239, "2.35:1, 2.39:1, 2.40:1, a custom ratio or a custom bar thickness.");
            CustomRatio = Range(config, "Custom Ratio", 2f, 1.2f, 4f, "Width to height of the picture left between the bars.");
            Thickness = Range(config, "Thickness", 0.1f, 0f, LetterboxGeometry.MaximumThickness, "Height of each bar as a share of the picture, for Custom Thickness.");
            Color = config.Bind(Section, "Color", "000000", "Colour of the bars, as a hex code.");
            Opacity = Range(config, "Opacity", 1f, 0.1f, 1f, "How solid the bars are.");
            Duration = Range(config, "Duration", 0.6f, 0f, MaximumDuration, "Seconds the bars take to open and close.");
            Easing = config.Bind(Section, "Easing", TransitionStyle.EaseInOut, "How the bars move: Linear, EaseIn, EaseOut, EaseInOut or Smooth. Cut moves them at once.");
            ToggleKey = config.Bind(Section, "Toggle Key", Key.None, "Open or close the bars.");
        }

        internal ConfigEntry<bool> Enabled { get; }

        internal ConfigEntry<LetterboxShape> Shape { get; }

        internal ConfigEntry<float> CustomRatio { get; }

        internal ConfigEntry<float> Thickness { get; }

        internal ConfigEntry<string> Color { get; }

        internal ConfigEntry<float> Opacity { get; }

        internal ConfigEntry<float> Duration { get; }

        internal ConfigEntry<TransitionStyle> Easing { get; }

        internal ConfigEntry<Key> ToggleKey { get; }

        internal float BarShare(float frameAspect) =>
            LetterboxGeometry.BarShare(Shape.Value, frameAspect, CustomRatio.Value, Thickness.Value);

        private static ConfigEntry<float> Range(ConfigFile config, string key, float value, float minimum, float maximum, string description) =>
            config.Bind(Section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(minimum, maximum)));
    }
}
