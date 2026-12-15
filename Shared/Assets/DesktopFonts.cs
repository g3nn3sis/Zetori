// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Zetori.Shared.Assets
{
    internal static class DesktopFonts
    {
        private const int SamplingPointSize = 90;

        private static readonly Dictionary<string, Font?> fonts = new Dictionary<string, Font?>();

        internal static Font? Find(string name)
        {
            if (fonts.TryGetValue(name, out Font? font)) return font;
            TMP_FontAsset? asset = Array.Find(AssetManager.discoveredFonts, candidate => candidate.name == name);
            if (asset == null) return null;
            try { font = Create(asset); }
            catch (Exception e) { Log.Exception(e, $"Preparing font {name} for the desktop failed"); }
            fonts[name] = font;
            return font;
        }

        private static Font? Create(TMP_FontAsset asset)
        {
            if (BundledFonts.FileOf(asset) is string path)
            {
                var file = new Font(path) { hideFlags = HideFlags.HideAndDontSave };
                return Loads(file) ? file : null;
            }
            Font source = asset.sourceFontFile;
            return source != null && Loads(source) ? source : AtlasFont.Create(asset);
        }

        private static bool Loads(Font font) => FontEngine.LoadFontFace(font, SamplingPointSize) == FontEngineError.Success;
    }
}
