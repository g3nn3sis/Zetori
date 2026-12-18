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

        internal static Color Sample(float t) => Ramp.Sample(t);

        internal static Color SampleAt(float u, float v) => Ramp.SampleAt(u, v);

        internal static string ToHex(IReadOnlyList<Color> colors) => GradientRamp.ToHex(colors);

        internal static List<Color> ParseColors(string saved) => GradientRamp.ParseColors(saved);

        internal static bool TryParseHex(string part, out Color color) => GradientRamp.TryParseHex(part, out color);

        internal static void Save(IReadOnlyList<Color> colors) => CasterConfig.PanelGradientColors.Value = ToHex(colors);
    }
}
