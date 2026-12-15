// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using UnityEngine;

namespace Zetori.UI.Gradients
{
    internal static class PanelGradient
    {
        internal static readonly GradientRamp Ramp = new GradientRamp(
            () => CasterConfig.PanelGradient.Value,
            () => CasterConfig.PanelGradientAnimated.Value,
            () => CasterConfig.PanelGradientDirection.Value,
            () => CasterConfig.PanelGradientColors.Value);

        internal const int MinimumStops = GradientRamp.MinimumStops;
        internal const int MaximumStops = GradientRamp.MaximumStops;
        internal const int RampLength = GradientRamp.RampLength;

        internal static bool Active => Ramp.Active;

        internal static bool Animated => Ramp.Animated;

        internal static GradientDirection Direction => Ramp.Direction;

        internal static int Version => Ramp.Version;

        internal static IReadOnlyList<Color> Stops => Ramp.Stops;

        internal static float Phase => Ramp.Phase;

        internal static Texture2D Horizontal => Ramp.Horizontal;

        internal static Texture2D Vertical => Ramp.Vertical;

        internal static Color Sample(float t) => Ramp.Sample(t);

        internal static Color SampleAt(float u, float v) => Ramp.SampleAt(u, v);

        internal static byte RampIndex(float u, float v) => Ramp.RampIndex(u, v);

        internal static void FillRamp(Color32[] ramp) => Ramp.FillRamp(ramp);

        internal static Rect HorizontalRange(float start, float end) => Ramp.HorizontalRange(start, end);

        internal static Rect VerticalRange(float top, float bottom) => Ramp.VerticalRange(top, bottom);

        internal static float Position(float u, float v) => Ramp.Position(u, v);

        internal static float HorizontalCoordinate(float t) => Ramp.HorizontalCoordinate(t);

        internal static float VerticalCoordinate(float t) => Ramp.VerticalCoordinate(t);

        internal static string ToHex(IReadOnlyList<Color> colors) => GradientRamp.ToHex(colors);

        internal static List<Color> ParseColors(string saved) => GradientRamp.ParseColors(saved);

        internal static bool TryParseHex(string part, out Color color) => GradientRamp.TryParseHex(part, out color);

        internal static void Save(IReadOnlyList<Color> colors) => CasterConfig.PanelGradientColors.Value = ToHex(colors);
    }
}
