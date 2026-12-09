// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using UnityEngine;

namespace Zetori.UI
{
    internal static class PanelGradient
    {
        internal const int MinimumStops = 2;
        internal const int MaximumStops = 10;
        private const int TextureLength = 256;
        private const char Separator = ',';
        private const string HexPrefix = "#";

        private static readonly List<Color> stops = new List<Color>();
        private static string? parsedFrom;
        private static Texture2D? horizontal;
        private static Texture2D? vertical;

        internal static bool Active => CasterConfig.PanelGradient.Value && Stops.Count >= MinimumStops;

        internal static GradientDirection Direction => CasterConfig.PanelGradientDirection.Value;

        internal static IReadOnlyList<Color> Stops
        {
            get
            {
                string saved = CasterConfig.PanelGradientColors.Value;
                if (!ReferenceEquals(saved, parsedFrom)) Parse(saved);
                return stops;
            }
        }

        internal static Texture2D Horizontal => horizontal ??= Textures.CreateGradient(Stops, TextureLength, false);

        internal static Texture2D Vertical => vertical ??= Textures.CreateGradient(Stops, TextureLength, true);

        internal static Color Sample(float t) => Textures.Sample(Stops, t);

        internal static float Position(float u, float v) => Direction switch
        {
            GradientDirection.Vertical => v,
            GradientDirection.DiagonalDown => (u + v) * 0.5f,
            GradientDirection.DiagonalUp => (u + 1f - v) * 0.5f,
            _ => u
        };

        internal static float HorizontalCoordinate(float t) => (0.5f + Mathf.Clamp01(t) * (TextureLength - 1)) / TextureLength;

        internal static float VerticalCoordinate(float t) => 1f - HorizontalCoordinate(t);

        internal static void Save(IReadOnlyList<Color> colors)
        {
            var hex = new string[Mathf.Min(colors.Count, MaximumStops)];
            for (int i = 0; i < hex.Length; i++) hex[i] = ColorUtility.ToHtmlStringRGB(colors[i]);
            CasterConfig.PanelGradientColors.Value = string.Join(Separator.ToString(), hex);
        }

        private static void Parse(string saved)
        {
            parsedFrom = saved;
            stops.Clear();
            foreach (string part in saved.Split(Separator))
            {
                if (stops.Count == MaximumStops) break;
                if (ColorUtility.TryParseHtmlString(HexPrefix + part.Trim().TrimStart('#'), out Color color)) stops.Add(new Color(color.r, color.g, color.b));
            }
            DestroyTextures();
        }

        private static void DestroyTextures()
        {
            if (horizontal != null) UnityEngine.Object.Destroy(horizontal);
            if (vertical != null) UnityEngine.Object.Destroy(vertical);
            horizontal = vertical = null;
        }
    }
}
