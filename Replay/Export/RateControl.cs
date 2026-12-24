// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal readonly struct RateControl
    {
        internal const int MinimumKbps = 500;
        internal const int MaximumKbps = 400000;

        private RateControl(bool usesBitrate, RenderQuality level, int kbps)
        {
            UsesBitrate = usesBitrate;
            Level = level;
            Kbps = kbps;
        }

        internal bool UsesBitrate { get; }
        internal RenderQuality Level { get; }
        internal int Kbps { get; }

        internal static RateControl Quality(RenderQuality level) => new RateControl(false, level, 0);

        internal static RateControl Bitrate(int kbps) =>
            new RateControl(true, RenderQuality.High, Math.Max(MinimumKbps, Math.Min(MaximumKbps, kbps)));
    }
}
