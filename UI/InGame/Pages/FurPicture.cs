// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player.Rig;

namespace Zetori.UI.InGame.Pages
{
    internal sealed class FurPicture
    {
        private static readonly Rect Whole = new Rect(0f, 0f, 1f, 1f);

        private Texture? texture;

        internal FurPicture() => Picture = TryShow;

        internal Thumbnail Picture { get; }

        internal Color Tint { get; private set; } = Color.white;

        internal Texture? Texture => texture;

        internal void Use(RigSkin skin)
        {
            texture = skin.Texture;
            Tint = skin.Tint;
        }

        private bool TryShow(out Texture shown, out Rect uv, out float aspect)
        {
            shown = texture != null ? texture : Texture2D.whiteTexture;
            uv = Whole;
            aspect = shown.width / (float)Mathf.Max(1, shown.height);
            return true;
        }
    }
}
