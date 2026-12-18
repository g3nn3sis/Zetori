// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Gradients
{
    internal sealed class GradientRamp : IDisposable
    {
        private readonly Func<bool> enabled;
        private readonly Func<bool> animated;
        private readonly Func<GradientDirection> direction;
        private readonly Func<string> colors;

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
        private const float DiagonalRowHeight = 2f;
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

        public bool Active => enabled() && Stops.Count >= MinimumStops;

        public bool Animated => Active && animated();

        public GradientDirection Direction => direction();

        public int Version { get; private set; }

        public IReadOnlyList<Color> Stops
        {
            get
            {
                string saved = colors();
                if (!ReferenceEquals(saved, parsedFrom)) Parse(saved);
                return stops;
            }
        }

        public float Phase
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

        private float Period => Stops.Count / (Stops.Count - 1f);

        private Texture2D Horizontal
        {
            get
            {
                SyncTextures();
                return horizontal ??= CreateGradient(Sampler, TextureLength * TextureLengthFactor, false);
            }
        }

        private Texture2D Vertical
        {
            get
            {
                SyncTextures();
                return vertical ??= CreateGradient(Sampler, TextureLength * TextureLengthFactor, true);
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

        private Color RestingSample(float t) => Sample(Stops, t);

        private Rect HorizontalRange(float start, float end)
        {
            if (!Animated)
            {
                float from = HorizontalCoordinate(start);
                return new Rect(from, 0f, HorizontalCoordinate(end) - from, 1f);
            }
            (float cycleStart, float cycleWidth) = CycleRange(start, end);
            return new Rect(cycleStart, 0f, cycleWidth, 1f);
        }

        private Rect VerticalRange(float top, float bottom)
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

        private static float HorizontalCoordinate(float t) => (0.5f + Mathf.Clamp01(t) * (TextureLength - 1)) / TextureLength;

        private static float VerticalCoordinate(float t) => 1f - HorizontalCoordinate(t);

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
            if (wrapped <= 1f) return Sample(Stops, wrapped);
            return Color.Lerp(Stops[Stops.Count - 1], Stops[0], (wrapped - 1f) / (Period - 1f));
        }

        private (float From, float Width) CycleRange(float start, float end)
        {
            float length = CycleTextureLengths * Period;
            float low = Mathf.Repeat(Mathf.Min(start, end) - Phase, Period) / length;
            float width = (end - start) / length;
            return (end >= start ? low : low - width, width);
        }

        private static Texture2D CreateGradient(Func<float, Color> sampler, int length, bool vertical)
        {
            var texture = new Texture2D(vertical ? 1 : length, vertical ? length : 1, TextureFormat.ARGB32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[length];
            for (int i = 0; i < length; i++)
            {
                float t = (i + 0.5f) / length;
                pixels[i] = sampler(vertical ? 1f - t : t);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Color Sample(IReadOnlyList<Color> stops, float t)
        {
            if (stops.Count == 0) return Color.white;
            if (stops.Count == 1) return stops[0];
            float position = Mathf.Clamp01(t) * (stops.Count - 1);
            int index = Mathf.Min(Mathf.FloorToInt(position), stops.Count - 2);
            return Color.Lerp(stops[index], stops[index + 1], position - index);
        }

        internal void DrawRect(Rect target, Rect span, float alpha)
        {
            if (target.width <= 0f || target.height <= 0f) return;
            Color previous = GUI.color;
            GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * alpha);
            try { DrawStrips(target, span); }
            finally { GUI.color = previous; }
        }

        private void DrawStrips(Rect target, Rect span)
        {
            GradientDirection direction = Direction;
            if (direction == GradientDirection.Vertical || (direction != GradientDirection.Horizontal && target.height > target.width))
            {
                float u = RelativeX(span, target.center.x);
                DrawVerticalEdge(target, Position(u, RelativeY(span, target.yMin)), Position(u, RelativeY(span, target.yMax)));
                return;
            }
            int rows = direction == GradientDirection.Horizontal ? 1 : Mathf.Max(1, Mathf.CeilToInt(target.height / DiagonalRowHeight));
            float rowHeight = target.height / rows;
            for (int i = 0; i < rows; i++)
            {
                var strip = new Rect(target.x, target.y + rowHeight * i, target.width, rowHeight);
                float v = RelativeY(span, strip.center.y);
                DrawHorizontalEdge(strip, Position(RelativeX(span, strip.xMin), v), Position(RelativeX(span, strip.xMax), v));
            }
        }

        private static float RelativeX(Rect span, float x) => span.width > 0f ? Mathf.Clamp01((x - span.x) / span.width) : 0f;

        private static float RelativeY(Rect span, float y) => span.height > 0f ? Mathf.Clamp01((y - span.y) / span.height) : 0f;

        private void DrawHorizontalEdge(Rect area, float start, float end)
        {
            if (area.width <= 0f) return;
            GUI.DrawTextureWithTexCoords(area, Horizontal, HorizontalRange(start, end));
        }

        private void DrawVerticalEdge(Rect area, float top, float bottom)
        {
            if (area.height <= 0f) return;
            GUI.DrawTextureWithTexCoords(area, Vertical, VerticalRange(top, bottom));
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
