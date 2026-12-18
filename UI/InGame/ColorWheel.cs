// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.InGame
{
    internal sealed class ColorWheel : IDisposable
    {
        private const int WheelPixels = 256;
        private const float FullTurn = Mathf.PI * 2f;

        private Texture2D? opaqueWheel;

        public Texture2D WheelOn(Color background) =>
            opaqueWheel != null ? opaqueWheel : opaqueWheel = CreateColorWheel(WheelPixels, background);

        public void Dispose()
        {
            if (opaqueWheel != null) UnityEngine.Object.Destroy(opaqueWheel);
            opaqueWheel = null;
        }

        private static Texture2D CreateColorWheel(int size, Color background)
        {
            var texture = new Texture2D(size, size, TextureFormat.ARGB32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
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
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        public static Vector2 HueSaturationAround(Vector2 upwardOffset, float radius)
        {
            float hue = Mathf.Repeat(Mathf.Atan2(upwardOffset.y, upwardOffset.x) / FullTurn, 1f);
            return new Vector2(hue, Mathf.Clamp01(upwardOffset.magnitude / Mathf.Max(radius, Mathf.Epsilon)));
        }

        public static Vector2 UpwardOffsetOf(float hue, float saturation, float radius)
        {
            float angle = hue * FullTurn;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * saturation * radius;
        }
    }
}
