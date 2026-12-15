// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Storage
{
    internal static class ReplayCount
    {
        private const int MaxCount = 256 * 1024 * 1024;

        internal static int Read(BinaryReader reader)
        {
            int count = reader.ReadInt32();
            if (count < 0 || count > MaxCount) throw new InvalidDataException($"Implausible count {count}.");
            return count;
        }
    }
}
