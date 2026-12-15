// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Desktop.Styling;
using UnityEngine;

namespace Zetori.UI.Gradients
{
    internal sealed class GradientRamp : IDisposable
    {
        private readonly Theme? theme;
        private readonly Func<bool>? enabled;
        private readonly Func<bool>? animated;
        private readonly Func<GradientDirection>? direction;
        private readonly Func<string>? colors;
        private int revision = -1;

        public GradientRamp(Theme theme)
        {
            this.theme = theme;
            RestSampler = RestingSample;
            CycleSampler = t => SampleCycle(t * CycleTextureLengths * Period);
        }

        public GradientRamp(Func<bool> enabled, Func<bool> animated, Func<GradientDirection> direction, Func<string> colors)
        {
            this.enabled = enabled;
            this.animated = animated;
            this.direction = direction;
            this.colors = colors;
            RestSampler = RestingSample;
            CycleSampler = t => SampleCycle(t * CycleTextureLengths * Period);
        }

        public const int MinimumStops = 2;
        public const int MaximumStops = 10;
        public const int RampLength = 256;
        private const int TextureLength = 256;
        private const int CycleTextureLengths = 2;
        private const float ScrollSpeed = 0.2f;
        private const char Separator = ',';
        private const string HexPrefix = "#";

        private readonly List<Color> stops = new List<Color>();
        private readonly Func<float, Color> RestSampler;
        private readonly Func<float, Color> CycleSampler;

        private string? parsedFrom;
        private Texture2D? horizontal;
        private Texture2D? vertical;
        private bool texturesCycle;
        private int phaseFrame = -1;
        private float phase;

        public bool Active => (theme?.Gradient ?? enabled!()) && Stops.Count >= MinimumStops;

        public bool Animated => Active && (theme?.Animated ?? animated!());

        public GradientDirection Direction => direction?.Invoke() ?? GradientDirection.Horizontal;

        public int Version { get; private set; }

        public IReadOnlyList<Color> Stops
        {
            get
            {
                if (theme != null)
                {
                    if (theme.Revision != revision)
                    {
                        stops.Clear();
                        stops.Add(theme.Accent);
                        stops.Add(theme.Secondary);
                        revision = theme.Revision;
                        Version++;
                        DestroyTextures();
                    }
                    return stops;
                }
                string saved = colors!();
                if (!ReferenceEquals(saved, parsedFrom)) Parse(saved);
                return stops;
            }
        }

        public float Phase
        {
            get
            {
                if (!Animated) return 0f;
                if (theme != null) return -theme.Phase * Period;
                int frame = Time.frameCount;
                if (frame == phaseFrame) return phase;
                phaseFrame = frame;
                phase = Mathf.Repeat(Time.unscaledTime * ScrollSpeed, Period);
                return phase;
            }
        }

        private float Period => Stops.Count / (Stops.Count - 1f);

        public Texture2D Horizontal
        {
            get
            {
                SyncTextures();
                return horizontal ??= Textures.CreateGradient(Sampler, TextureLength * TextureLengthFactor, false);
            }
        }

        public Texture2D Vertical
        {
            get
            {
                SyncTextures();
                return vertical ??= Textures.CreateGradient(Sampler, TextureLength * TextureLengthFactor, true);
            }
        }

        private Func<float, Color> Sampler => texturesCycle ? CycleSampler : RestSampler;

        private int TextureLengthFactor => texturesCycle ? CycleTextureLengths : 1;

        public Color Sample(float t) => Animated ? SampleCycle(t - Phase) : RestingSample(t);

        public Color SampleAt(float u, float v) => Sample(Position(u, v));

        public byte RampIndex(float u, float v) => (byte)Mathf.RoundToInt(Mathf.Clamp01(Position(u, v)) * (RampLength - 1));

        public void FillRamp(Color32[] ramp)
        {
            for (int i = 0; i < RampLength; i++) ramp[i] = Sample(i / (RampLength - 1f));
        }

        private Color RestingSample(float t) => Textures.Sample(Stops, t);

        public Rect HorizontalRange(float start, float end)
        {
            if (!Animated)
            {
                float from = HorizontalCoordinate(start);
                return new Rect(from, 0f, HorizontalCoordinate(end) - from, 1f);
            }
            (float cycleStart, float cycleWidth) = CycleRange(start, end);
            return new Rect(cycleStart, 0f, cycleWidth, 1f);
        }

        public Rect VerticalRange(float top, float bottom)
        {
            if (!Animated)
            {
                float from = VerticalCoordinate(bottom);
                return new Rect(0f, from, 1f, VerticalCoordinate(top) - from);
            }
            (float cycleStart, float cycleWidth) = CycleRange(top, bottom);
            return new Rect(0f, 1f - cycleStart - cycleWidth, 1f, cycleWidth);
        }

        public float Position(float u, float v) => Direction switch
        {
            GradientDirection.Vertical => v,
            GradientDirection.DiagonalDown => (u + v) * 0.5f,
            GradientDirection.DiagonalUp => (u + 1f - v) * 0.5f,
            _ => u
        };

        public float HorizontalCoordinate(float t) => (0.5f + Mathf.Clamp01(t) * (TextureLength - 1)) / TextureLength;

        public float VerticalCoordinate(float t) => 1f - HorizontalCoordinate(t);

        public static string ToHex(IReadOnlyList<Color> colors)
        {
            var hex = new string[Mathf.Min(colors.Count, MaximumStops)];
            for (int i = 0; i < hex.Length; i++) hex[i] = ColorUtility.ToHtmlStringRGB(colors[i]);
            return string.Join(Separator.ToString(), hex);
        }

        public static List<Color> ParseColors(string saved)
        {
            var colors = new List<Color>();
            foreach (string part in saved.Split(Separator))
            {
                if (colors.Count == MaximumStops) break;
                if (TryParseHex(part, out Color color)) colors.Add(color);
            }
            return colors;
        }

        public static bool TryParseHex(string part, out Color color)
        {
            if (!ColorUtility.TryParseHtmlString(HexPrefix + part.Trim().TrimStart('#'), out Color parsed))
            {
                color = default;
                return false;
            }
            color = new Color(parsed.r, parsed.g, parsed.b);
            return true;
        }

        private Color SampleCycle(float position)
        {
            float wrapped = Mathf.Repeat(position, Period);
            if (wrapped <= 1f) return Textures.Sample(Stops, wrapped);
            return Color.Lerp(Stops[Stops.Count - 1], Stops[0], (wrapped - 1f) / (Period - 1f));
        }

        private (float From, float Width) CycleRange(float start, float end)
        {
            float length = CycleTextureLengths * Period;
            float low = Mathf.Repeat(Mathf.Min(start, end) - Phase, Period) / length;
            float width = (end - start) / length;
            return (end >= start ? low : low - width, width);
        }

        private void SyncTextures()
        {
            bool cycle = Animated;
            if (cycle == texturesCycle) return;
            DestroyTextures();
            texturesCycle = cycle;
        }

        private void Parse(string saved)
        {
            parsedFrom = saved;
            stops.Clear();
            stops.AddRange(ParseColors(saved));
            Version++;
            DestroyTextures();
        }

        public void Dispose() => DestroyTextures();

        private void DestroyTextures()
        {
            if (horizontal != null) UnityEngine.Object.Destroy(horizontal);
            if (vertical != null) UnityEngine.Object.Destroy(vertical);
            horizontal = vertical = null;
        }
    }
}
