// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Gradients;

namespace Zetori.UI.Toasts.Spatial
{
    internal sealed class SpatialToastGradient : IDisposable
    {
        private const int LinePixels = 64;
        private const float PhaseStep = 0.02f;

        private readonly Texture2D ringTexture;
        private readonly Texture2D lineTexture;
        private readonly Sprite ringSprite;
        private readonly Sprite lineSprite;
        private readonly (int Index, Vector2 Position, float Coverage)[] ringShape;
        private readonly Color32[] ringPixels;
        private readonly Color32[] ramp = new Color32[GradientRamp.RampLength];
        private (int Version, GradientDirection Direction) baked = (-1, default);
        private float bakedPhase;
        private GradientRamp? bakedRamp;
        private readonly Color32[] pixels = new Color32[LinePixels];

        internal SpatialToastGradient(float width, float height)
        {
            const int scale = SpatialToastAssets.PixelsPerUnit;
            ringTexture = NewTexture(Mathf.RoundToInt(width * scale), Mathf.RoundToInt(height * scale));
            lineTexture = NewTexture(LinePixels, 1);
            ringSprite = Sprite.Create(ringTexture, new Rect(0f, 0f, ringTexture.width, ringTexture.height), new Vector2(0.5f, 0.5f), scale, 0, SpriteMeshType.FullRect);
            lineSprite = Sprite.Create(lineTexture, new Rect(0f, 0f, LinePixels, 1f), new Vector2(0.5f, 0.5f), LinePixels);
            ringShape = RingShape(ringTexture.width, ringTexture.height);
            ringPixels = new Color32[ringTexture.width * ringTexture.height];
        }

        internal void Apply(SpriteRenderer ring, SpriteRenderer line, GradientRamp gradient)
        {
            var wanted = (gradient.Version, gradient.Direction);
            float phase = gradient.Phase;
            if (gradient != bakedRamp || wanted != baked || Mathf.Abs(phase - bakedPhase) >= PhaseStep)
            {
                bakedRamp = gradient;
                baked = wanted;
                bakedPhase = phase;
                BakeRing(gradient);
                BakeLine(gradient);
            }
            if (ring.sprite != ringSprite) ring.sprite = ringSprite;
            if (line.sprite != lineSprite) line.sprite = lineSprite;
        }

        private static (int Index, Vector2 Position, float Coverage)[] RingShape(int width, int height)
        {
            const int corner = PanelSkin.CornerRadius * SpatialToastAssets.PixelsPerUnit;
            const int border = PanelSkin.BorderThickness * SpatialToastAssets.PixelsPerUnit;
            var shape = new List<(int Index, Vector2 Position, float Coverage)>();
            for (int y = 0; y < height; y++)
            {
                bool edgeRow = y < border || y >= height - border;
                for (int x = 0; x < width; x++)
                {
                    if (x == corner && !edgeRow) x = width - corner;
                    bool straightEdge = x >= corner && x < width - corner;
                    float coverage = straightEdge ? 1f : RoundedRingCoverage(x, y, width, height, corner, border);
                    if (coverage > 0f) shape.Add((y * width + x, new Vector2((x + 0.5f) / width, 1f - (y + 0.5f) / height), coverage));
                }
            }
            return shape.ToArray();
        }

        private static float RoundedRingCoverage(int x, int y, int width, int height, int corner, int border)
        {
            float outer = Textures.RoundedCoverage(x, y, width, height, corner);
            bool inside = x >= border && y >= border && x < width - border && y < height - border;
            float inner = inside ? Textures.RoundedCoverage(x - border, y - border, width - border * 2, height - border * 2, corner - border) : 0f;
            return Mathf.Clamp01(outer - inner);
        }

        private void BakeRing(GradientRamp gradient)
        {
            gradient.FillRamp(ramp);
            foreach ((int index, Vector2 position, float coverage) in ringShape)
            {
                Color32 color = ramp[gradient.RampIndex(position.x, position.y)];
                color.a = (byte)Mathf.RoundToInt(color.a * coverage);
                ringPixels[index] = color;
            }
            ringTexture.SetPixels32(ringPixels);
            ringTexture.Apply(false);
        }

        private void BakeLine(GradientRamp gradient)
        {
            for (int x = 0; x < LinePixels; x++) pixels[x] = gradient.Sample((x + 0.5f) / LinePixels);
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
