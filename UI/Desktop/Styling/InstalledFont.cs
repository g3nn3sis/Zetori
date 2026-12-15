// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using CoreFontAsset = UnityEngine.TextCore.Text.FontAsset;
using Object = UnityEngine.Object;

namespace Zetori.UI.Desktop.Styling
{
    internal static class InstalledFont
    {
        private const int SamplingPointSize = 90;

        internal static Font? Create(string family, int size)
        {
            Font font = Font.CreateDynamicFontFromOSFont(family, size);
            if (FontEngine.LoadFontFace(font, SamplingPointSize) == FontEngineError.Success || Installed(family)) return font;
            Object.Destroy(font);
            return null;
        }

        private static bool Installed(string family)
        {
            CoreFontAsset face = CoreFontAsset.CreateFontAsset(family, "Regular");
            if (face == null) return false;
            Object.Destroy(face);
            return true;
        }
    }
}
