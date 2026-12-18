// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using Rinoka.Icons;
using UnityEngine;
using Zetori.Base;

namespace Zetori.UI.Icons
{
    internal static class IconLibrary
    {
        private const string ResourcePrefix = "Zetori.Icons.Panels.";
        private const string ResourceExtension = ".svg";

        private static readonly Dictionary<IconGlyph, IconGraphic?> graphics = new Dictionary<IconGlyph, IconGraphic?>();

        internal static Texture2D? CreateTexture(IconGlyph glyph, int size, Func<float, float, Color>? tint = null) =>
            Graphic(glyph) is IconGraphic graphic ? SvgIcon.CreateTexture(graphic, glyph.ToString(), size, tint) : null;

        internal static Mesh? CreateMesh(IconGlyph glyph) =>
            Graphic(glyph) is IconGraphic graphic ? SvgIcon.CreateMesh(graphic, glyph.ToString()) : null;

        private static IconGraphic? Graphic(IconGlyph glyph)
        {
            if (graphics.TryGetValue(glyph, out IconGraphic? cached)) return cached;
            IconGraphic? graphic = Load(glyph);
            graphics[glyph] = graphic;
            return graphic;
        }

        internal static string? Svg(IconGlyph glyph)
        {
            string resource = ResourcePrefix + glyph.ToString().ToLowerInvariant() + ResourceExtension;
            byte[]? data = EmbeddedResources.Read(resource);
            if (data == null)
            {
                Log.Error($"Missing embedded icon {resource}.");
                return null;
            }
            return Encoding.UTF8.GetString(data);
        }

        private static IconGraphic? Load(IconGlyph glyph)
        {
            string? svg = Svg(glyph);
            if (svg == null) return null;
            try { return SvgIcon.Parse(svg); }
            catch (Exception e)
            {
                Log.Exception(e, $"Reading the icon {glyph} failed");
                return null;
            }
        }
    }
}
