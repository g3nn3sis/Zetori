// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Zetori.UI.Toasts.Spatial
{
    internal sealed class SpatialToastAssets : IDisposable
    {
        internal const int PixelsPerUnit = 3;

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

            const int corner = PanelSkin.CornerRadius * PixelsPerUnit;
            const int shadowCorner = (PanelSkin.CornerRadius + PanelSkin.ShadowBlur) * PixelsPerUnit;
            const int frameSize = corner * 2 + 2;
            Fill = Sliced(Textures.CreateTexture(frameSize, frameSize, Color.white, Color.white, 0, corner), corner);
            Ring = Sliced(Textures.CreateRing(frameSize, PanelSkin.BorderThickness * PixelsPerUnit, corner), corner);
            Shadow = Sliced(Textures.CreateShadow(shadowCorner * 2 + 2, corner, PanelSkin.ShadowBlur * PixelsPerUnit), shadowCorner);
            Disc = Plain(Textures.CreateDisc((int)ToastRenderer.DiscDiameter * PixelsPerUnit), PixelsPerUnit);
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

        private static Sprite Sliced(Texture2D texture, int border) => Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));

        private static Sprite Plain(Texture2D texture, float pixelsPerUnit) => Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), pixelsPerUnit);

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
