// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Gradients;

namespace Zetori.Notifications
{
    internal sealed class NotificationGradientSprite : IDisposable
    {
        private const int Width = 128;
        private const int Height = 64;
        private const int Shades = 256;
        private const float PhaseStep = 0.005f;

        private readonly Texture2D texture;
        private readonly Sprite sprite;
        private readonly Color32[] pixels = new Color32[Width * Height];
        private readonly Color32[] shades = new Color32[Shades];
        private readonly float[] across = new float[Width];
        private readonly float[] down = new float[Height];
        private (int Version, GradientDirection Direction, Vector2 Size, int Corner) baked;
        private float bakedPhase = float.NaN;

        internal NotificationGradientSprite()
        {
            texture = new Texture2D(Width, Height, TextureFormat.ARGB32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            const int border = NotificationStyle.SliceBorder;
            sprite = Sprite.Create(texture, new Rect(0f, 0f, Width, Height), new Vector2(0.5f, 0.5f), NotificationStyle.PixelsPerUnit, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.hideFlags = HideFlags.HideAndDontSave;
        }

        internal Sprite Bake(Vector2 size, int cornerRadius)
        {
            var wanted = (PanelGradient.Version, PanelGradient.Direction, size, cornerRadius);
            float phase = PanelGradient.Phase;
            if (wanted == baked && Mathf.Abs(phase - bakedPhase) < PhaseStep) return sprite;
            baked = wanted;
            bakedPhase = phase;
            Paint(size, cornerRadius);
            return sprite;
        }

        private void Paint(Vector2 size, int cornerRadius)
        {
            for (int i = 0; i < Shades; i++) shades[i] = PanelGradient.Sample(i / (Shades - 1f));
            for (int x = 0; x < Width; x++) across[x] = Relative(x + 0.5f, Width, size.x);
            for (int y = 0; y < Height; y++) down[y] = 1f - Relative(y + 0.5f, Height, size.y);
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    Color32 color = shades[Mathf.RoundToInt(PanelGradient.Position(across[x], down[y]) * (Shades - 1))];
                    color.a = (byte)Mathf.RoundToInt(255f * UI.Textures.RoundedCoverage(x, y, Width, Height, cornerRadius));
                    pixels[y * Width + x] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        private static float Relative(float pixel, int pixelCount, float length)
        {
            const float border = NotificationStyle.SliceBorder;
            float edge = border / NotificationStyle.PixelsPerUnit;
            float position = pixel < border ? pixel / NotificationStyle.PixelsPerUnit
                : pixel > pixelCount - border ? length - (pixelCount - pixel) / NotificationStyle.PixelsPerUnit
                : edge + (pixel - border) / (pixelCount - border * 2f) * (length - edge * 2f);
            return Mathf.Clamp01(position / length);
        }

        public void Dispose()
        {
            if (sprite != null) UnityEngine.Object.Destroy(sprite);
            if (texture != null) UnityEngine.Object.Destroy(texture);
        }
    }
}
