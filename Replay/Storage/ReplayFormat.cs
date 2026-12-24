// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Storage
{
    internal static class ReplayFormat
    {
        internal const uint Magic = 0x50524347;
        internal const int CurrentVersion = 11;
        internal const int LastVersionWithoutHandTapSounds = 10;
        internal const int LastVersionWithoutHandTaps = 9;
        internal const int LastVersionWithoutCosmetics = 7;
        internal const string NotAReplayMessage = "Not a Zetori replay.";

        internal static bool CanRead(int version) =>
            version is CurrentVersion or LastVersionWithoutHandTapSounds or LastVersionWithoutHandTaps or LastVersionWithoutCosmetics;

        internal static int ReadVersion(BinaryReader reader)
        {
            if (reader.ReadUInt32() != Magic) throw new InvalidDataException(NotAReplayMessage);
            int version = reader.ReadInt32();
            if (!CanRead(version)) throw new InvalidDataException($"Replay format {version} is from another Zetori version and cannot be played; record it again.");
            return version;
        }
    }
}
