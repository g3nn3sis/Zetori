// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Sky.Live.Rendering
{
    internal static class LiveSkyIds
    {
        internal static readonly int Air = Shader.PropertyToID("_ZetoriLiveAir");
        internal static readonly int Galaxy = Shader.PropertyToID("_ZetoriLiveGalaxy");
        internal static readonly int CloudsBefore = Shader.PropertyToID("_ZetoriLiveCloudsA");
        internal static readonly int CloudsAfter = Shader.PropertyToID("_ZetoriLiveCloudsB");
        internal static readonly int Noise = Shader.PropertyToID("_ZetoriLiveNoise");
        internal static readonly int Target = Shader.PropertyToID("_ZetoriLiveTarget");
        internal static readonly int Weather = Shader.PropertyToID("_ZetoriLiveWeather");
        internal static readonly int CloudLight = Shader.PropertyToID("_ZetoriLiveCloudLight");
        internal static readonly int CloudColor = Shader.PropertyToID("_ZetoriLiveCloudColor");
        internal static readonly int Peaks = Shader.PropertyToID("_ZetoriLivePeaks");
        internal static readonly int PeakView = Shader.PropertyToID("_ZetoriLivePeakView");
        internal static readonly int Sun = Shader.PropertyToID("_ZetoriLiveSun");
        internal static readonly int Moon = Shader.PropertyToID("_ZetoriLiveMoon");
        internal static readonly int Night = Shader.PropertyToID("_ZetoriLiveNight");
        internal static readonly int View = Shader.PropertyToID("_ZetoriLiveView");
        internal static readonly int Blend = Shader.PropertyToID("_ZetoriLiveBlend");
        internal static readonly int Stars = Shader.PropertyToID("_ZetoriLiveStars");
        internal static readonly int GalaxyFrame = Shader.PropertyToID("_ZetoriLiveGalaxyFrame");
    }
}
