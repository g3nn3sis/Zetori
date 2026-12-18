// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Shared.Assets
{
    internal static class RoundedSprite
    {
        internal static Sprite Create(int size, int cornerRadius, int sliceBorder, float pixelsPerUnit, int outline = 0, int blur = 0)
        {
            int innerSize = size - 2 * blur;
            var pixels = new Color32[size * size];
            Color color = blur > 0 ? Color.black : Color.white;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var mask = new RoundedMask(x - blur, y - blur, innerSize, innerSize, cornerRadius);
                    if (blur > 0) color.a = mask.Shadow(blur);
                    else if (mask.Coverage <= 0f) continue;
                    else if (outline > 0) color.a = mask.Outline(outline);
                    else color.a = mask.Coverage;
                    pixels[y * size + x] = color;
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.ARGB32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var rect = new Rect(0f, 0f, size, size);
            var borders = new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder);
            Sprite sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect, borders);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
