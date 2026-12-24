// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Sky;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Previews
{
    internal static class PhotoNames
    {
        internal const string PlainForest = "look-off";
        internal const string Looks = "looks";
        internal const string Effects = "effects";

        internal static string Of(ZfxPreset preset) => $"look-{preset.Name.ToLowerInvariant().Replace(' ', '-')}";

        internal static string Of(SkyMoment moment) => $"time-{moment.ToString().ToLowerInvariant()}";

        internal static string OfLiveSky(SkyMoment moment) => $"sky-live-{moment.ToString().ToLowerInvariant()}";

        internal static string OfSky(string image) => $"sky-{Path.GetFileNameWithoutExtension(image)}";
    }
}
