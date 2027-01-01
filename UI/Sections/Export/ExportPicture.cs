// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.InGame;

namespace Zetori.UI.Sections.Export
{
    internal static class ExportPicture
    {
        private static readonly Rect Whole = new Rect(0f, 0f, 1f, 1f);
        private static readonly Dictionary<Texture, Thumbnail> Pictures = new Dictionary<Texture, Thumbnail>(1);

        internal static void Draw(IControlSurface surface, Texture picture)
        {
            if (surface is DesktopSurface desktop) desktop.Picture(Of(picture), (float)picture.width / picture.height);
            else if (surface is InGameSurface headset) headset.Tile("Preview", false, Of(picture), Nothing, true, true);
        }

        private static Thumbnail Of(Texture picture)
        {
            if (Pictures.TryGetValue(picture, out Thumbnail shown)) return shown;
            Pictures.Clear();
            shown = (out Texture texture, out Rect uv, out float aspect) =>
            {
                bool alive = picture != null;
                texture = picture!;
                uv = Whole;
                aspect = alive ? (float)picture!.width / picture.height : 1f;
                return alive;
            };
            Pictures.Add(picture, shown);
            return shown;
        }

        private static void Nothing() { }
    }
}
