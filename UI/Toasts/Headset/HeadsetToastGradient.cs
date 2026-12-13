// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Gradients;

namespace Zetori.UI.Toasts.Headset
{
    internal sealed class HeadsetToastGradient : IDisposable
    {
        private const int LinePixels = 64;
        private const float PhaseStep = 0.02f;

        private readonly Texture2D ringTexture;
        private readonly Texture2D lineTexture;
        private readonly Sprite ringSprite;
        private readonly Sprite lineSprite;
        private (int Version, GradientDirection Direction) baked = (-1, default);
        private float bakedPhase;

        internal HeadsetToastGradient(float width, float height)
        {
            const int scale = HeadsetToastAssets.PixelsPerUnit;
            ringTexture = NewTexture(Mathf.RoundToInt(width * scale), Mathf.RoundToInt(height * scale));
            lineTexture = NewTexture(LinePixels, 1);
            ringSprite = Sprite.Create(ringTexture, new Rect(0f, 0f, ringTexture.width, ringTexture.height), new Vector2(0.5f, 0.5f), scale);
            lineSprite = Sprite.Create(lineTexture, new Rect(0f, 0f, LinePixels, 1f), new Vector2(0.5f, 0.5f), LinePixels);
        }

        internal void Apply(SpriteRenderer ring, SpriteRenderer line)
        {
            var wanted = (PanelGradient.Version, PanelGradient.Direction);
            float phase = PanelGradient.Phase;
            if (wanted != baked || Mathf.Abs(phase - bakedPhase) >= PhaseStep)
            {
                baked = wanted;
                bakedPhase = phase;
                BakeRing();
                BakeLine();
            }
            if (ring.sprite != ringSprite)
            {
                ring.drawMode = SpriteDrawMode.Simple;
                ring.sprite = ringSprite;
            }
            if (line.sprite != lineSprite) line.sprite = lineSprite;
        }

        private void BakeRing()
        {
            int width = ringTexture.width;
            int height = ringTexture.height;
            const int corner = PanelSkin.CornerRadius * HeadsetToastAssets.PixelsPerUnit;
            const int border = PanelSkin.BorderThickness * HeadsetToastAssets.PixelsPerUnit;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float outer = Textures.RoundedCoverage(x, y, width, height, corner);
                    bool inside = x >= border && y >= border && x < width - border && y < height - border;
                    float inner = inside ? Textures.RoundedCoverage(x - border, y - border, width - border * 2, height - border * 2, corner - border) : 0f;
                    float coverage = Mathf.Clamp01(outer - inner);
                    if (coverage <= 0f) continue;
                    Color color = PanelGradient.SampleAt((x + 0.5f) / width, 1f - (y + 0.5f) / height);
                    color.a *= coverage;
                    pixels[y * width + x] = color;
                }
            }
            ringTexture.SetPixels32(pixels);
            ringTexture.Apply(false);
        }

        private void BakeLine()
        {
            var pixels = new Color32[LinePixels];
            for (int x = 0; x < LinePixels; x++) pixels[x] = PanelGradient.Sample((x + 0.5f) / LinePixels);
            lineTexture.SetPixels32(pixels);
            lineTexture.Apply(false);
        }

        private static Texture2D NewTexture(int width, int height) => new Texture2D(width, height, TextureFormat.ARGB32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        public void Dispose()
        {
            UnityEngine.Object.Destroy(ringSprite);
            UnityEngine.Object.Destroy(lineSprite);
            UnityEngine.Object.Destroy(ringTexture);
            UnityEngine.Object.Destroy(lineTexture);
        }
    }
}
