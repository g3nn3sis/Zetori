// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Zfx.Shaders.Grading
{
    internal static class GradeLut
    {
        internal const int Size = 32;
        internal const int Width = Size * Size;
        internal const int BytesPerTexel = 4;
        internal const int ByteCount = Width * Size * BytesPerTexel;

        private const float Expansion = 0.92f;
        private const float MiddleGrey = 0.18f;
        private const float WarmthStrength = 0.22f;
        private const float TintStrength = 0.16f;
        private const float HueKept = 0.75f;

        internal static void Bake(ZfxLook look, byte[] texels)
        {
            if (texels.Length != ByteCount) throw new ArgumentException("The grading table has the wrong size.", nameof(texels));
            var grade = new Grade(look);
            int index = 0;
            for (int green = 0; green < Size; green++)
            {
                for (int column = 0; column < Width; column++)
                {
                    float r = ToLinear((column % Size) / (Size - 1f));
                    float g = ToLinear(green / (Size - 1f));
                    float b = ToLinear((column / Size) / (Size - 1f));
                    grade.Apply(ref r, ref g, ref b);
                    texels[index++] = Quantize(ToEncoded(r));
                    texels[index++] = Quantize(ToEncoded(g));
                    texels[index++] = Quantize(ToEncoded(b));
                    texels[index++] = byte.MaxValue;
                }
            }
        }

        internal static (float R, float G, float B) Graded(ZfxLook look, float red, float green, float blue)
        {
            float r = ToLinear(Clamp01(red));
            float g = ToLinear(Clamp01(green));
            float b = ToLinear(Clamp01(blue));
            new Grade(look).Apply(ref r, ref g, ref b);
            return (ToEncoded(r), ToEncoded(g), ToEncoded(b));
        }

        private static byte Quantize(float value) => (byte)(Clamp01(value) * 255f + 0.5f);

        private static float ToLinear(float value) =>
            value <= 0.04045f ? value / 12.92f : (float)Math.Pow((value + 0.055f) / 1.055f, 2.4f);

        private static float ToEncoded(float value)
        {
            float clamped = Clamp01(value);
            return clamped <= 0.0031308f ? clamped * 12.92f : 1.055f * (float)Math.Pow(clamped, 1f / 2.4f) - 0.055f;
        }

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

        private static float Luma(float r, float g, float b) => r * 0.2126f + g * 0.7152f + b * 0.0722f;

        private readonly struct Grade
        {
            private readonly float gain;
            private readonly float contrast;
            private readonly float saturation;
            private readonly float vibrance;
            private readonly float red;
            private readonly float green;
            private readonly float blue;
            private readonly float filmic;
            private readonly float fade;
            private readonly float shadowTint;
            private readonly float highlightTint;
            private readonly (float R, float G, float B) shadow;
            private readonly (float R, float G, float B) highlight;

            internal Grade(ZfxLook look)
            {
                gain = (float)Math.Pow(2.0, look[ZfxControl.Exposure]);
                contrast = 1f + look[ZfxControl.Contrast] * (look[ZfxControl.Contrast] > 0f ? 0.8f : 0.7f);
                saturation = 1f + look[ZfxControl.Saturation];
                vibrance = look[ZfxControl.Vibrance];
                float warmth = look[ZfxControl.Temperature] * WarmthStrength;
                float magenta = look[ZfxControl.Tint] * TintStrength;
                float r = (1f + warmth) * (1f + magenta * 0.5f);
                float g = 1f - magenta;
                float b = (1f - warmth) * (1f + magenta * 0.5f);
                float balance = Luma(r, g, b);
                red = r / balance;
                green = g / balance;
                blue = b / balance;
                filmic = look[ZfxControl.Filmic];
                fade = look[ZfxControl.Fade];
                shadow = Hue(look[ZfxControl.ShadowHue]);
                shadowTint = look[ZfxControl.ShadowTint];
                highlight = Hue(look[ZfxControl.HighlightHue]);
                highlightTint = look[ZfxControl.HighlightTint];
            }

            internal void Apply(ref float r, ref float g, ref float b)
            {
                Expand(ref r, ref g, ref b);
                r *= gain * red;
                g *= gain * green;
                b *= gain * blue;
                r = Contrasted(r);
                g = Contrasted(g);
                b = Contrasted(b);
                Saturate(ref r, ref g, ref b);
                float neutralR = r, neutralG = g, neutralB = b;
                Compress(ref neutralR, ref neutralG, ref neutralB);
                float peak = Math.Max(r, Math.Max(g, b));
                float kept = peak > 0f ? Film(peak) / peak : 0f;
                r = Lerp(neutralR, Lerp(Film(r), r * kept, HueKept), filmic);
                g = Lerp(neutralG, Lerp(Film(g), g * kept, HueKept), filmic);
                b = Lerp(neutralB, Lerp(Film(b), b * kept, HueKept), filmic);
                SplitTone(ref r, ref g, ref b);
                r = Faded(r);
                g = Faded(g);
                b = Faded(b);
            }

            private float Contrasted(float value) =>
                value <= 0f ? 0f : MiddleGrey * (float)Math.Pow(value / MiddleGrey, contrast);

            private void Saturate(ref float r, ref float g, ref float b)
            {
                float luma = Luma(r, g, b);
                float peak = Math.Max(r, Math.Max(g, b));
                float chroma = peak <= 0f ? 0f : (peak - Math.Min(r, Math.Min(g, b))) / peak;
                float amount = saturation * (1f + vibrance * (1f - chroma));
                r = Math.Max(0f, luma + (r - luma) * amount);
                g = Math.Max(0f, luma + (g - luma) * amount);
                b = Math.Max(0f, luma + (b - luma) * amount);
            }

            private void SplitTone(ref float r, ref float g, ref float b)
            {
                float luma = Clamp01(Luma(r, g, b));
                float gloom = (1f - luma) * (1f - luma);
                float dark = gloom * gloom * (1f - luma) * shadowTint;
                float bright = luma * highlightTint;
                r = Toned(r, shadow.R, dark, highlight.R, bright);
                g = Toned(g, shadow.G, dark, highlight.G, bright);
                b = Toned(b, shadow.B, dark, highlight.B, bright);
            }

            private static float Toned(float value, float shadow, float dark, float highlight, float bright)
            {
                float lifted = value + (shadow - 0.5f) * dark * 0.09f;
                return Math.Max(0f, lifted * (1f + (highlight - 0.5f) * bright * 0.9f));
            }

            private float Faded(float value) => value * (1f - fade * 0.08f) + fade * 0.022f;

            private static float Film(float value)
            {
                float x = value * 0.78f;
                return Clamp01(x * (2.51f * x + 0.03f) / (x * (2.43f * x + 0.59f) + 0.14f));
            }

            private static void Expand(ref float r, ref float g, ref float b)
            {
                float scale = 1f / (1f - Expansion * Math.Max(r, Math.Max(g, b)));
                r *= scale;
                g *= scale;
                b *= scale;
            }

            private static void Compress(ref float r, ref float g, ref float b)
            {
                float scale = 1f / (1f + Expansion * Math.Max(r, Math.Max(g, b)));
                r *= scale;
                g *= scale;
                b *= scale;
            }

            private static float Lerp(float from, float to, float amount) => from + (to - from) * amount;

            private static (float R, float G, float B) Hue(float degrees)
            {
                float hue = degrees / 60f;
                return (Channel(hue), Channel(hue + 4f), Channel(hue + 2f));
            }

            private static float Channel(float hue)
            {
                float wrapped = hue % 6f;
                return Clamp01(Math.Abs(wrapped - 3f) - 1f);
            }
        }
    }
}
