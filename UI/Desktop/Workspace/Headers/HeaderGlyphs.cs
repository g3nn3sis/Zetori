// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.Workspace.Headers
{
    internal sealed class HeaderGlyphs : IDisposable
    {
        private const string Frame = "<svg viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2.6'>";
        private readonly IconGraphic close = Shape("<path d='M5 5L19 19M19 5L5 19'/>");
        private readonly IconGraphic maximize = Shape("<rect x='4' y='4' width='16' height='16'/>");
        private readonly IconGraphic restore = Shape("<rect x='3' y='9' width='12' height='12'/><path d='M9 6V3H21V15H18'/>");
        private readonly IconGraphic pin = Shape("<path d='M8 4H16M9.5 4V13M14.5 4V13M5 14H19M12 14V22'/>");
        private readonly IconGraphic menu = Shape("<g fill='currentColor' stroke='none'><circle cx='4' cy='12' r='2.4'/>" +
            "<circle cx='12' cy='12' r='2.4'/><circle cx='20' cy='12' r='2.4'/></g>");
        private readonly Dictionary<(IconGraphic Shape, int Pixels), Texture2D?> textures = new();
        private float scale;

        internal IconGraphic? For(HeaderAction action, bool active) => action switch
        {
            HeaderAction.Menu => menu,
            HeaderAction.Pin => pin,
            HeaderAction.Maximize => active ? restore : maximize,
            HeaderAction.Close => close,
            _ => null
        };

        internal Texture2D? Texture(IconGraphic shape, int pixels, float uiScale)
        {
            if (scale != uiScale) Dispose();
            scale = uiScale;
            if (textures.TryGetValue((shape, pixels), out var texture)) return texture;
            texture = SvgIcon.CreateTexture(shape, "header", pixels);
            textures.Add((shape, pixels), texture);
            return texture;
        }

        public void Dispose()
        {
            foreach (var texture in textures.Values) Release(texture);
            textures.Clear();
        }

        private static IconGraphic Shape(string body) => SvgReader.Read(Frame + body + "</svg>");

        private static void Release(Texture2D? texture)
        {
            if (texture is not null && texture != null) UnityEngine.Object.Destroy(texture);
        }
    }
}
