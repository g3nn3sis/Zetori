// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Player;
using UnityEngine;

namespace Zetori.Hud
{
    internal static class HudColors
    {
        internal static readonly Color Box = new Color(0.05f, 0.05f, 0.06f, 0.74f);
        internal static readonly Color Accent = new Color(1f, 0.55f, 0.15f, 1f);
        internal static readonly Color Tagged = new Color(1f, 0.33f, 0.05f, 1f);
        internal static readonly Color Dim = new Color(1f, 1f, 1f, 0.6f);
        internal static readonly Color Band = new Color(0.04f, 0.04f, 0.05f, 0.8f);
        internal static readonly Color UntaggedSlash = new Color(1f, 1f, 1f, 0.35f);
        internal static readonly Color CheatAmber = new Color(0.95f, 0.75f, 0.2f, 1f);
        internal static readonly Color FpsGood = new Color(0.3f, 0.9f, 0.3f);
        internal static readonly Color FpsWarn = new Color(0.95f, 0.85f, 0.3f);
        internal static readonly Color FpsBad = new Color(0.95f, 0.3f, 0.3f);
        internal static readonly string TaggedHex = ColorUtility.ToHtmlStringRGB(Tagged);

        internal static Color Fps(int fps)
        {
            if (fps >= FrameRateThresholds.Good) return FpsGood;
            if (fps >= FrameRateThresholds.Warning) return FpsWarn;
            return FpsBad;
        }
    }
}
