// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Assets;
using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Styles.Classic
{
    internal static class ClassicBox
    {
        private const int TextureSize = 96;
        private const int CornerRadius = 16;
        private const int SliceBorder = 16;
        private const float PixelsPerUnit = 100f;

        private static Sprite? sprite;

        internal static Image Add(GameObject target)
        {
            Image image = target.AddComponent<Image>();
            image.sprite = sprite != null ? sprite : sprite = RoundedSprite.Create(TextureSize, CornerRadius, SliceBorder, PixelsPerUnit);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = HudColors.Box;
            image.raycastTarget = false;
            return image;
        }
    }
}
