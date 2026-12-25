// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using UnityEngine;
using Zetori.Base;

namespace Zetori.UI.Icons
{
    internal static class IconLibrary
    {
        private const string ResourcePrefix = "Zetori.Icons.Panels.";
        private const string ResourceExtension = ".svg";

        private static readonly object gate = new object();
        private static readonly Dictionary<IconGlyph, IconGraphic?> graphics = new Dictionary<IconGlyph, IconGraphic?>();
        private static readonly Dictionary<IconGlyph, IconGeometry?> geometries = new Dictionary<IconGlyph, IconGeometry?>();

        internal static void Preload(int pixels) => Task.Run(() =>
        {
            foreach (IconGlyph glyph in Enum.GetValues(typeof(IconGlyph)))
            {
                Graphic(glyph)?.Coverage(pixels);
                Geometry(glyph);
            }
        });

        internal static Mesh? CreateMesh(IconGlyph glyph) =>
            Geometry(glyph) is IconGeometry geometry ? SvgIcon.CreateMesh(geometry, glyph.ToString()) : null;

        internal static IconGraphic? Graphic(IconGlyph glyph)
        {
            lock (gate)
            {
                if (graphics.TryGetValue(glyph, out IconGraphic? cached)) return cached;
                IconGraphic? graphic = Load(glyph);
                graphics[glyph] = graphic;
                return graphic;
            }
        }

        private static IconGeometry? Geometry(IconGlyph glyph)
        {
            lock (gate)
            {
                if (geometries.TryGetValue(glyph, out IconGeometry? cached)) return cached;
                IconGeometry? geometry = Shape(glyph);
                geometries[glyph] = geometry;
                return geometry;
            }
        }

        private static IconGeometry? Shape(IconGlyph glyph)
        {
            if (Graphic(glyph) is not IconGraphic graphic) return null;
            try { return IconTessellator.Tessellate(graphic); }
            catch (Exception e)
            {
                Log.Exception(e, $"Shaping the icon {glyph} failed");
                return null;
            }
        }

        private static IconGraphic? Load(IconGlyph glyph)
        {
            string resource = ResourcePrefix + glyph.ToString().ToLowerInvariant() + ResourceExtension;
            byte[]? data = EmbeddedResources.Read(resource);
            if (data == null)
            {
                Log.Error($"Missing embedded icon {resource}.");
                return null;
            }
            try { return SvgReader.Read(Encoding.UTF8.GetString(data)); }
            catch (Exception e)
            {
                Log.Exception(e, $"Reading the icon {glyph} failed");
                return null;
            }
        }
    }
}
