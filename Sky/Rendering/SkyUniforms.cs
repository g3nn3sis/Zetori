// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Sky.Rendering
{
    internal static class SkyUniforms
    {
        internal const string StereoKeyword = "ZETORI_STEREO";
        internal static readonly int First = Shader.PropertyToID("_ZetoriSkyA");
        internal static readonly int Second = Shader.PropertyToID("_ZetoriSkyB");
        internal static readonly int Parameters = Shader.PropertyToID("_ZetoriSkyParams");
        internal static readonly int Motion = Shader.PropertyToID("_ZetoriSkyMotion");
        internal static readonly int Tint = Shader.PropertyToID("_ZetoriSkyTint");
        internal static readonly int Haze = Shader.PropertyToID("_ZetoriSkyHaze");
        internal static readonly int Stars = Shader.PropertyToID("_ZetoriSkyStars");
        internal static readonly int Sun = Shader.PropertyToID("_ZetoriSkySun");
        internal static readonly int SunColor = Shader.PropertyToID("_ZetoriSkySunColor");
        internal static readonly int Glow = Shader.PropertyToID("_ZetoriSkyGlow");
    }
}
