// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal static class Textures
    {
        internal static (byte, byte, byte, byte)[] RoundedPixels(int width, int height, (byte, byte, byte, byte) fill, (byte, byte, byte, byte) border, int thickness, int radius)
        {
            var pixels = new (byte, byte, byte, byte)[width * height];
            float inner = Math.Max(0, radius - thickness);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float outer = Clamp01(0.5f - RoundedDistance(px, py, width, height, radius));
                    if (outer <= 0) continue;
                    float amount = Clamp01(0.5f - RoundedDistance(px - thickness, py - thickness, width - thickness * 2, height - thickness * 2, inner));
                    pixels[y * width + x] = (Mix(border.Item1, fill.Item1, amount), Mix(border.Item2, fill.Item2, amount),
                        Mix(border.Item3, fill.Item3, amount), (byte)Math.Round(Mix(border.Item4, fill.Item4, amount) * outer));
                }
            }
            return pixels;
        }

        internal static (byte, byte, byte, byte)[] ShadowPixels(int size, int radius, int blur)
        {
            var pixels = new (byte, byte, byte, byte)[size * size];
            int inner = size - blur * 2;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = Clamp01(0.5f - RoundedDistance(x + 0.5f - blur, y + 0.5f - blur, inner, inner, radius) / (blur * 2f));
                    pixels[y * size + x] = (0, 0, 0, (byte)Math.Round(alpha * alpha * (3f - 2f * alpha) * 255f));
                }
            }
            return pixels;
        }

        internal static (byte, byte, byte, byte)[] TrianglePixels(int width, int height, bool pointsDown) =>
            Coverage(width, height, (u, v) => Math.Abs(u - 0.5f) <= 0.5f * (pointsDown ? v : 1 - v));

        internal static (byte, byte, byte, byte)[] RightTrianglePixels(int width, int height) =>
            Coverage(width, height, (u, v) => Math.Abs(v - 0.5f) <= 0.5f * (1 - u));

        internal static (byte, byte, byte, byte)[] TickPixels(int size) =>
            Coverage(size, size, (x, y) => x >= 0.17f && x <= 0.84f &&
                Math.Abs(y - (0.29f + Math.Abs(x - 0.42f))) <= 0.1f);

        internal static Texture2D CreateTick(int size) => Build(size, size, TickPixels(size));

        private static (byte, byte, byte, byte)[] Coverage(int width, int height, Func<float, float, bool> inside)
        {
            const int samples = 4;
            var pixels = new (byte, byte, byte, byte)[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int covered = 0;
                    for (int sy = 0; sy < samples; sy++)
                        for (int sx = 0; sx < samples; sx++)
                            if (inside((x + (sx + 0.5f) / samples) / width, (y + (sy + 0.5f) / samples) / height)) covered++;
                    pixels[y * width + x] = (255, 255, 255, (byte)Math.Round(255f * covered / (samples * samples)));
                }
            }
            return pixels;
        }

        internal static Texture2D CreateTriangle(int width, int height, bool pointsDown) => Build(width, height, TrianglePixels(width, height, pointsDown));

        internal static Texture2D CreateRightTriangle(int width, int height) => Build(width, height, RightTrianglePixels(width, height));

        internal static Texture2D CreateTexture(int width, int height, Color32 fill, Color32 border, int thickness, int radius) =>
            Build(width, height, RoundedPixels(width, height, (fill.r, fill.g, fill.b, fill.a), (border.r, border.g, border.b, border.a), thickness, radius));

        internal static Texture2D CreateRing(int size, int thickness, int radius) =>
            CreateTexture(size, size, new Color32(255, 255, 255, 0), new Color32(255, 255, 255, 255), thickness, radius);

        internal static Texture2D CreateDisc(int diameter) =>
            CreateTexture(diameter, diameter, new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), 0, diameter / 2);

        internal static Texture2D CreateShadow(int size, int radius, int blur) => Build(size, size, ShadowPixels(size, radius, blur));

        internal static (byte, byte, byte, byte)[] RampPixels(int length)
        {
            var pixels = new (byte, byte, byte, byte)[Math.Max(0, length)];
            for (int i = 0; i < pixels.Length; i++)
            {
                float t = pixels.Length > 1 ? (float)i / (pixels.Length - 1) : 0;
                pixels[i] = (255, 255, 255, (byte)Math.Round(255f * (1 - t * t * (3 - 2 * t))));
            }
            return pixels;
        }

        internal static Texture2D CreateRamp(int length) => Build(1, length, RampPixels(length));

        internal static Texture2D CreateBrightness() => Build(2, 1, new (byte, byte, byte, byte)[] { (255, 255, 255, 0), (255, 255, 255, 255) });

        internal static Texture2D CreateShimmer()
        {
            var pixels = new (byte, byte, byte, byte)[32];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = (255, 255, 255, (byte)Math.Round(255 * Math.Sin(Math.PI * i / (pixels.Length - 1))));
            return Build(pixels.Length, 1, pixels);
        }

        internal static Texture2D CreateGloss(int length)
        {
            var pixels = RampPixels(length);
            Array.Reverse(pixels);
            return Build(1, length, pixels);
        }

        internal static Texture2D Build(int width, int height, (byte, byte, byte, byte)[] pixels)
        {
            var colors = new Color32[pixels.Length];
            for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(pixels[i].Item1, pixels[i].Item2, pixels[i].Item3, pixels[i].Item4);
            var texture = new Texture2D(width, height, TextureFormat.ARGB32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(colors);
            texture.Apply(false, true);
            return texture;
        }

        private static float Clamp01(float value) => Math.Max(0, Math.Min(1, value));

        private static byte Mix(byte from, byte to, float amount) => (byte)Math.Round(from + (to - from) * amount);

        internal static float RoundedDistance(float x, float y, float width, float height, float radius)
        {
            float cx = width * 0.5f, cy = height * 0.5f;
            float qx = Math.Abs(x - cx) - (cx - radius);
            float qy = Math.Abs(y - cy) - (cy - radius);
            float ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
            return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0) - radius;
        }
    }
}
