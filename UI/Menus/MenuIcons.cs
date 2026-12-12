// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Icons;

namespace Zetori.UI.Menus
{
    internal sealed class MenuIcons : IDisposable
    {
        internal const float Size = 16f;

        private readonly Dictionary<IconGlyph, Texture2D?> textures = new Dictionary<IconGlyph, Texture2D?>();
        private float builtScale;

        internal void Ensure(float scale)
        {
            if (Mathf.Approximately(scale, builtScale)) return;
            DestroyTextures();
            builtScale = scale;
        }

        internal void Draw(Rect area, IconGlyph glyph, Color tint)
        {
            if (Event.current.type != EventType.Repaint) return;
            Texture2D? texture = TextureOf(glyph);
            if (texture == null) return;
            Color previous = GUI.color;
            GUI.color = previous * tint;
            GUI.DrawTexture(area, texture);
            GUI.color = previous;
        }

        private Texture2D? TextureOf(IconGlyph glyph)
        {
            if (textures.TryGetValue(glyph, out Texture2D? texture)) return texture;
            texture = IconLibrary.CreateTexture(glyph, Mathf.Max(1, Mathf.RoundToInt(Size * builtScale)), null);
            textures[glyph] = texture;
            return texture;
        }

        private void DestroyTextures()
        {
            foreach (Texture2D? texture in textures.Values)
                if (texture != null) UnityEngine.Object.Destroy(texture);
            textures.Clear();
        }

        public void Dispose() => DestroyTextures();
    }
}
