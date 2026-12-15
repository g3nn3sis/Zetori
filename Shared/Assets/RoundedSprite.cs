// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Shared.Assets
{
    internal static class RoundedSprite
    {
        internal static Sprite Create(int size, int cornerRadius, int sliceBorder, float pixelsPerUnit)
        {
            Texture2D texture = Zetori.UI.Desktop.Textures.CreateTexture(size, size, Color.white, Color.white, 0, cornerRadius);
            texture.hideFlags = HideFlags.HideAndDontSave;
            var rect = new Rect(0f, 0f, size, size);
            var borders = new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder);
            Sprite sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect, borders);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
