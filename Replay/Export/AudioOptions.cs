// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal readonly struct AudioOptions
    {
        internal const int MinimumKbps = 64;
        internal const int MaximumKbps = 320;
        internal const int DefaultKbps = 192;

        internal AudioOptions(bool includeVoices, bool includeEffects, bool useMixer, int aacKbps = DefaultKbps)
        {
            IncludeVoices = includeVoices;
            IncludeEffects = includeEffects;
            UseMixer = useMixer;
            AacKbps = Math.Max(MinimumKbps, Math.Min(MaximumKbps, aacKbps));
        }

        internal bool IncludeVoices { get; }
        internal bool IncludeEffects { get; }
        internal bool UseMixer { get; }
        internal int AacKbps { get; }
        internal bool Enabled => IncludeVoices || IncludeEffects;

        internal static AudioOptions Default => new AudioOptions(true, true, true);
    }
}
