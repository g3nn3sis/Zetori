// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Shared;
using System.Text;

namespace Zetori.Replay.Storage
{
    internal static class SidecarFile
    {
        private const string DamagedSuffix = ".bad";
        private const int HeaderBytes = 4 * sizeof(int);
        private const uint ChecksumSeed = 2166136261;
        private const uint ChecksumPrime = 16777619;

        internal static SidecarState Read(string path, uint magic, int version, Action<BinaryReader, int> read)
        {
            if (!File.Exists(path)) return SidecarState.Missing;
            byte[] content = File.ReadAllBytes(path);
            using var reader = new BinaryReader(new MemoryStream(content, writable: false), Encoding.UTF8);
            try
            {
                if (reader.ReadUInt32() != magic) return SidecarState.Damaged;
                int found = reader.ReadInt32();
                if (found > version) return SidecarState.Newer;
                if (found < 1 || reader.ReadInt32() != content.Length - HeaderBytes || reader.ReadUInt32() != Checksum(content, HeaderBytes))
                    return SidecarState.Damaged;
                read(reader, found);
                return SidecarState.Loaded;
            }
            catch (Exception) { return SidecarState.Damaged; }
        }

        internal static bool Write(string path, uint magic, int version, Action<BinaryWriter> write, Action<BinaryReader, int>? check = null)
        {
            SidecarState existing = Read(path, magic, version, check ?? ((_, _) => { }));
            if (existing == SidecarState.Newer) return false;
            byte[] payload = Serialize(write);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            if (existing == SidecarState.Damaged) SetAside(path);
            return AtomicFile.Write(path, stream =>
            {
                using var writer = new BinaryWriter(stream, Encoding.UTF8);
                writer.Write(magic);
                writer.Write(version);
                writer.Write(payload.Length);
                writer.Write(Checksum(payload, 0));
                writer.Write(payload);
            });
        }

        private static byte[] Serialize(Action<BinaryWriter> write)
        {
            using var buffer = new MemoryStream();
            using (var writer = new BinaryWriter(buffer, Encoding.UTF8, leaveOpen: true)) write(writer);
            return buffer.ToArray();
        }

        private static void SetAside(string path)
        {
            string aside = path + DamagedSuffix;
            File.Delete(aside);
            File.Move(path, aside);
            Log.Warning($"'{path}' was damaged and has been kept as '{aside}'.");
        }

        private static uint Checksum(byte[] bytes, int start)
        {
            uint hash = ChecksumSeed;
            for (int i = start; i < bytes.Length; i++) hash = unchecked((hash ^ bytes[i]) * ChecksumPrime);
            return hash;
        }
    }
}
