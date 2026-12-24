// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Cheats.Signals
{
    internal readonly struct RawStats
    {
        private const int NamedFlagBits = 14;
        private const int NamedFlagMask = (1 << NamedFlagBits) - 1;

        private readonly long packed;
        private readonly int flags;

        internal RawStats(long packed, int flags)
        {
            this.packed = packed;
            this.flags = flags;
        }

        internal short Ping => unchecked((short)packed);
        internal short Fps => unchecked((short)(packed >> 16));
        internal short TargetFps => unchecked((short)(packed >> 32));
        internal int NamedFlags => flags & NamedFlagMask;
        internal int UnusedStats => unchecked((ushort)(packed >> 48));
        internal int UnusedFlags => unchecked((int)((uint)flags >> NamedFlagBits));

        internal bool SameSettings(RawStats other) =>
            flags == other.flags && TargetFps == other.TargetFps && UnusedStats == other.UnusedStats;

        public override string ToString() =>
            $"stats 0x{packed:X16}, flags 0x{flags:X8}, unused stats 0x{UnusedStats:X4}, unused flags 0x{UnusedFlags:X5}, ping {Ping}, FPS {Fps}, target FPS {TargetFps}";
    }
}
