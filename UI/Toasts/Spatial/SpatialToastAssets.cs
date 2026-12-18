// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Shared.Assets;

namespace Zetori.UI.Toasts.Spatial
{
    internal sealed class SpatialToastAssets : IDisposable
    {
        internal const int PixelsPerUnit = 3;
        internal const int CornerRadius = 12;
        internal const int BorderThickness = 2;
        internal const int ShadowBlur = 10;
        internal const float ShadowOffset = 3f;

        private static readonly int GuiZTestMode = Shader.PropertyToID("unity_GUIZTestMode");

        internal SpatialToastAssets(TMP_FontAsset font, bool drawnOnTop)
        {
            Font = font;
            TextMaterial = new Material(font.material);
            SpriteMaterial = new Material(Canvas.GetDefaultCanvasMaterial());
            float depthTest = (float)(drawnOnTop ? CompareFunction.Always : CompareFunction.LessEqual);
            TextMaterial.SetFloat(ShaderUtilities.ShaderTag_ZTestMode, depthTest);
            SpriteMaterial.SetFloat(GuiZTestMode, depthTest);
            if (drawnOnTop) TextMaterial.renderQueue = SpriteMaterial.renderQueue = (int)RenderQueue.Overlay;

            const int corner = CornerRadius * PixelsPerUnit;
            const int shadowCorner = (CornerRadius + ShadowBlur) * PixelsPerUnit;
            const int frameSize = corner * 2 + 2;
            const int diameter = (int)ToastRenderer.DiscDiameter * PixelsPerUnit;
            Fill = RoundedSprite.Create(frameSize, corner, corner, PixelsPerUnit);
            Ring = RoundedSprite.Create(frameSize, corner, corner, PixelsPerUnit, outline: BorderThickness * PixelsPerUnit);
            Shadow = RoundedSprite.Create(shadowCorner * 2 + 2, corner, shadowCorner, PixelsPerUnit, blur: ShadowBlur * PixelsPerUnit);
            Disc = RoundedSprite.Create(diameter, diameter / 2, 0, PixelsPerUnit);
            Texture2D white = Texture2D.whiteTexture;
            Line = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), new Vector2(0.5f, 0.5f), white.width);
        }

        internal TMP_FontAsset Font { get; }
        internal Material TextMaterial { get; }
        internal Material SpriteMaterial { get; }
        internal Sprite Fill { get; }
        internal Sprite Ring { get; }
        internal Sprite Shadow { get; }
        internal Sprite Disc { get; }
        internal Sprite Line { get; }

        public void Dispose()
        {
            Destroy(Fill, true);
            Destroy(Ring, true);
            Destroy(Shadow, true);
            Destroy(Disc, true);
            Destroy(Line, false);
            UnityEngine.Object.Destroy(TextMaterial);
            UnityEngine.Object.Destroy(SpriteMaterial);
        }

        private static void Destroy(Sprite sprite, bool ownsTexture)
        {
            if (sprite == null) return;
            if (ownsTexture && sprite.texture != null) UnityEngine.Object.Destroy(sprite.texture);
            UnityEngine.Object.Destroy(sprite);
        }
    }
}
