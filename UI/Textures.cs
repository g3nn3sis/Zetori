// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI
{
    internal static class Textures
    {
        internal static Texture2D CreateTexture(int width, int height, Color32 fillColor, Color32 borderColor, int borderThickness, int cornerRadius)
        {
            var texture = new Texture2D(width, height, TextureFormat.ARGB32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            Color fill = fillColor;
            Color border = borderColor;
            float innerRadius = Mathf.Max(0, cornerRadius - borderThickness);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float outerAlpha = Mathf.Clamp01(0.5f - RoundedRectDistance(px, py, width, height, cornerRadius));
                    if (outerAlpha <= 0f) continue;
                    float innerDistance = RoundedRectDistance(px - borderThickness, py - borderThickness, width - borderThickness * 2, height - borderThickness * 2, innerRadius);
                    float fillAmount = Mathf.Clamp01(0.5f - innerDistance);
                    Color color = fillAmount > 0f ? Color.Lerp(border, fill, fillAmount) : border;
                    color.a *= outerAlpha;
                    pixels[y * width + x] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        internal static Texture2D CreateTriangle(int width, int height, Color32 color, bool pointsDown)
        {
            const int samples = 4;
            var texture = new Texture2D(width, height, TextureFormat.ARGB32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int covered = 0;
                    for (int sampleY = 0; sampleY < samples; sampleY++)
                    {
                        float v = (y + (sampleY + 0.5f) / samples) / height;
                        float halfWidth = 0.5f * (pointsDown ? v : 1f - v);
                        for (int sampleX = 0; sampleX < samples; sampleX++)
                        {
                            float u = (x + (sampleX + 0.5f) / samples) / width;
                            if (Mathf.Abs(u - 0.5f) <= halfWidth) covered++;
                        }
                    }
                    Color pixel = color;
                    pixel.a *= covered / (float)(samples * samples);
                    pixels[y * width + x] = pixel;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        internal static Texture2D CreateDisc(int diameter) => CreateTexture(diameter, diameter, Color.white, Color.white, 0, diameter / 2);

        internal static Texture2D CreateRing(int size, int thickness, int cornerRadius) =>
            CreateTexture(size, size, new Color32(255, 255, 255, 0), Color.white, thickness, cornerRadius);

        internal static Texture2D CreateShadow(int size, int cornerRadius, int blur)
        {
            var texture = NewTexture(size, size);
            var pixels = new Color32[size * size];
            int inner = size - blur * 2;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = RoundedRectDistance(x + 0.5f - blur, y + 0.5f - blur, inner, inner, cornerRadius);
                    float alpha = Mathf.Clamp01(0.5f - distance / (blur * 2f));
                    pixels[y * size + x] = new Color(0f, 0f, 0f, alpha * alpha * (3f - 2f * alpha));
                }
            }
            return Finish(texture, pixels);
        }

        internal static Texture2D CreateColorWheel(int size) => CreateColorWheel(size, Color.clear);

        internal static Texture2D CreateColorWheel(int size, Color background)
        {
            var texture = NewTexture(size, size);
            var pixels = new Color32[size * size];
            float center = size * 0.5f;
            float radius = center - 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float dy = y + 0.5f - center;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = Mathf.Clamp01(radius - distance + 0.5f);
                    if (edge <= 0f)
                    {
                        pixels[y * size + x] = background;
                        continue;
                    }
                    float hue = Mathf.Repeat(Mathf.Atan2(dy, dx) / (Mathf.PI * 2f), 1f);
                    Color color = Color.HSVToRGB(hue, Mathf.Clamp01(distance / radius), 1f);
                    pixels[y * size + x] = background.a > 0f ? Color.Lerp(background, color, edge) : new Color(color.r, color.g, color.b, edge);
                }
            }
            return Finish(texture, pixels);
        }

        internal static Texture2D CreateRamp(int width)
        {
            var texture = NewTexture(width, 1);
            var pixels = new Color32[width];
            for (int x = 0; x < width; x++) pixels[x] = new Color(1f, 1f, 1f, x / (float)(width - 1));
            return Finish(texture, pixels);
        }

        internal static Texture2D CreateGradient(IReadOnlyList<Color> stops, int length, bool vertical)
        {
            var texture = vertical ? NewTexture(1, length) : NewTexture(length, 1);
            var pixels = new Color32[length];
            for (int i = 0; i < length; i++)
            {
                float t = (i + 0.5f) / length;
                pixels[i] = Sample(stops, vertical ? 1f - t : t);
            }
            return Finish(texture, pixels);
        }

        internal static Color Sample(IReadOnlyList<Color> stops, float t)
        {
            if (stops.Count == 0) return Color.white;
            if (stops.Count == 1) return stops[0];
            float position = Mathf.Clamp01(t) * (stops.Count - 1);
            int index = Mathf.Min(Mathf.FloorToInt(position), stops.Count - 2);
            return Color.Lerp(stops[index], stops[index + 1], position - index);
        }

        private static Texture2D NewTexture(int width, int height) => new Texture2D(width, height, TextureFormat.ARGB32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        private static Texture2D Finish(Texture2D texture, Color32[] pixels)
        {
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static float RoundedRectDistance(float x, float y, float width, float height, float radius)
        {
            float centerX = width * 0.5f;
            float centerY = height * 0.5f;
            float qx = Mathf.Abs(x - centerX) - (centerX - radius);
            float qy = Mathf.Abs(y - centerY) - (centerY - radius);
            float outsideX = Mathf.Max(qx, 0f);
            float outsideY = Mathf.Max(qy, 0f);
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY) + inside - radius;
        }
    }
}
