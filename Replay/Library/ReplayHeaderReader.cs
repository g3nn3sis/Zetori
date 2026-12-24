// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Storage;
using System.IO.Compression;
using System.Text;

namespace Zetori.Replay.Library
{
    internal static class ReplayHeaderReader
    {
        private const int EnvironmentBytes = sizeof(float) + sizeof(int) + sizeof(bool);
        private const int EventBytes = sizeof(float) + 3 * sizeof(int);
        private const int MaxPlayers = 4096;
        private const int SkipBufferBytes = 4096;

        internal static bool TryRead(Stream source, out ReplayHeader header)
        {
            header = default;
            try
            {
                using var zip = new GZipStream(source, CompressionMode.Decompress, leaveOpen: true);
                using var reader = new BinaryReader(zip, Encoding.UTF8);
                int version = ReplayFormat.ReadVersion(reader);
                float duration = reader.ReadSingle();
                if (float.IsNaN(duration) || float.IsInfinity(duration) || duration < 0f) return false;
                var buffer = new byte[SkipBufferBytes];
                Skip(reader, (long)ReplayCount.Read(reader) * EnvironmentBytes, buffer);
                Skip(reader, (long)ReplayCount.Read(reader) * EventBytes, buffer);
                int players = ReplayCount.Read(reader);
                if (players > MaxPlayers) return false;
                header = new ReplayHeader(duration, version, players);
                return true;
            }
            catch (Exception e) when (e is IOException or InvalidDataException) { return false; }
        }

        private static void Skip(BinaryReader reader, long bytes, byte[] buffer)
        {
            while (bytes > 0)
            {
                int read = reader.Read(buffer, 0, (int)Math.Min(bytes, buffer.Length));
                if (read == 0) throw new EndOfStreamException();
                bytes -= read;
            }
        }
    }
}
