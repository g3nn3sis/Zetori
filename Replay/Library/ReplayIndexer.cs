// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    internal static class ReplayIndexer
    {
        internal static ReplayFacts? Read(string path, long length, long writeTicks)
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (!ReplayHeaderReader.TryRead(file, out ReplayHeader header)) return null;
            return new ReplayFacts(length, writeTicks, header.Duration, header.Version, header.PlayerCount,
                Array.Empty<string>(), string.Empty, false, 0, false);
        }
    }
}
