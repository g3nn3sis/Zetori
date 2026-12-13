// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using UnityEngine;

namespace Zetori.UI.Gradients
{
    internal static class PanelGradient
    {
        internal const int MinimumStops = 2;
        internal const int MaximumStops = 10;
        internal const int RampLength = 256;
        private const int TextureLength = 256;
        private const int CycleTextureLengths = 2;
        private const float ScrollSpeed = 0.2f;
        private const char Separator = ',';
        private const string HexPrefix = "#";

        private static readonly List<Color> stops = new List<Color>();
        private static readonly Func<float, Color> RestSampler = t => Textures.Sample(Stops, t);
        private static readonly Func<float, Color> CycleSampler = t => SampleCycle(t * CycleTextureLengths * Period);

        private static string? parsedFrom;
        private static Texture2D? horizontal;
        private static Texture2D? vertical;
        private static bool texturesCycle;
        private static int phaseFrame = -1;
        private static float phase;

        internal static bool Active => CasterConfig.PanelGradient.Value && Stops.Count >= MinimumStops;

        internal static bool Animated => Active && CasterConfig.PanelGradientAnimated.Value;

        internal static GradientDirection Direction => CasterConfig.PanelGradientDirection.Value;

        internal static int Version { get; private set; }

        internal static IReadOnlyList<Color> Stops
        {
            get
            {
                string saved = CasterConfig.PanelGradientColors.Value;
                if (!ReferenceEquals(saved, parsedFrom)) Parse(saved);
                return stops;
            }
        }

        internal static float Phase
        {
            get
            {
                if (!Animated) return 0f;
                int frame = Time.frameCount;
                if (frame == phaseFrame) return phase;
                phaseFrame = frame;
                phase = Mathf.Repeat(Time.unscaledTime * ScrollSpeed, Period);
                return phase;
            }
        }

        private static float Period => Stops.Count / (Stops.Count - 1f);

        internal static Texture2D Horizontal
        {
            get
            {
                SyncTextures();
                return horizontal ??= Textures.CreateGradient(Sampler, TextureLength * TextureLengthFactor, false);
            }
        }

        internal static Texture2D Vertical
        {
            get
            {
                SyncTextures();
                return vertical ??= Textures.CreateGradient(Sampler, TextureLength * TextureLengthFactor, true);
            }
        }

        private static Func<float, Color> Sampler => texturesCycle ? CycleSampler : RestSampler;

        private static int TextureLengthFactor => texturesCycle ? CycleTextureLengths : 1;

        internal static Color Sample(float t) => Animated ? SampleCycle(t - Phase) : RestingSample(t);

        internal static Color SampleAt(float u, float v) => Sample(Position(u, v));

        internal static byte RampIndex(float u, float v) => (byte)Mathf.RoundToInt(Mathf.Clamp01(Position(u, v)) * (RampLength - 1));

        internal static void FillRamp(Color32[] ramp)
        {
            for (int i = 0; i < RampLength; i++) ramp[i] = Sample(i / (RampLength - 1f));
        }

        private static Color RestingSample(float t) => Textures.Sample(Stops, t);

        internal static Rect HorizontalRange(float start, float end)
        {
            if (!Animated)
            {
                float from = HorizontalCoordinate(start);
                return new Rect(from, 0f, HorizontalCoordinate(end) - from, 1f);
            }
            (float cycleStart, float cycleWidth) = CycleRange(start, end);
            return new Rect(cycleStart, 0f, cycleWidth, 1f);
        }

        internal static Rect VerticalRange(float top, float bottom)
        {
            if (!Animated)
            {
                float from = VerticalCoordinate(bottom);
                return new Rect(0f, from, 1f, VerticalCoordinate(top) - from);
            }
            (float cycleStart, float cycleWidth) = CycleRange(top, bottom);
            return new Rect(0f, 1f - cycleStart - cycleWidth, 1f, cycleWidth);
        }

        internal static float Position(float u, float v) => Direction switch
        {
            GradientDirection.Vertical => v,
            GradientDirection.DiagonalDown => (u + v) * 0.5f,
            GradientDirection.DiagonalUp => (u + 1f - v) * 0.5f,
            _ => u
        };

        internal static float HorizontalCoordinate(float t) => (0.5f + Mathf.Clamp01(t) * (TextureLength - 1)) / TextureLength;

        internal static float VerticalCoordinate(float t) => 1f - HorizontalCoordinate(t);

        internal static void Save(IReadOnlyList<Color> colors) => CasterConfig.PanelGradientColors.Value = ToHex(colors);

        internal static string ToHex(IReadOnlyList<Color> colors)
        {
            var hex = new string[Mathf.Min(colors.Count, MaximumStops)];
            for (int i = 0; i < hex.Length; i++) hex[i] = ColorUtility.ToHtmlStringRGB(colors[i]);
            return string.Join(Separator.ToString(), hex);
        }

        internal static List<Color> ParseColors(string saved)
        {
            var colors = new List<Color>();
            foreach (string part in saved.Split(Separator))
            {
                if (colors.Count == MaximumStops) break;
                if (TryParseHex(part, out Color color)) colors.Add(color);
            }
            return colors;
        }

        internal static bool TryParseHex(string part, out Color color)
        {
            if (!ColorUtility.TryParseHtmlString(HexPrefix + part.Trim().TrimStart('#'), out Color parsed))
            {
                color = default;
                return false;
            }
            color = new Color(parsed.r, parsed.g, parsed.b);
            return true;
        }

        private static Color SampleCycle(float position)
        {
            float wrapped = Mathf.Repeat(position, Period);
            if (wrapped <= 1f) return Textures.Sample(Stops, wrapped);
            return Color.Lerp(Stops[Stops.Count - 1], Stops[0], (wrapped - 1f) / (Period - 1f));
        }

        private static (float From, float Width) CycleRange(float start, float end)
        {
            float length = CycleTextureLengths * Period;
            float low = Mathf.Repeat(Mathf.Min(start, end) - Phase, Period) / length;
            float width = (end - start) / length;
            return (end >= start ? low : low - width, width);
        }

        private static void SyncTextures()
        {
            bool cycle = Animated;
            if (cycle == texturesCycle) return;
            DestroyTextures();
            texturesCycle = cycle;
        }

        private static void Parse(string saved)
        {
            parsedFrom = saved;
            stops.Clear();
            stops.AddRange(ParseColors(saved));
            Version++;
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
