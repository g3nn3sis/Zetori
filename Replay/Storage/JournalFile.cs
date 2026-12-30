// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;

namespace Zetori.Replay.Storage
{
    internal sealed class JournalFile : IDisposable
    {
        internal const string Extension = ".gcjournal";
        private const uint Magic = 0x4E4A4347;
        private const int CurrentVersion = 1;

        private readonly FileStream file;
        private readonly BinaryWriter writer;

        internal JournalFile(string path, string map)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            writer = new BinaryWriter(file, Encoding.UTF8);
            writer.Write(Magic);
            writer.Write(CurrentVersion);
            writer.Write(map);
            file.Flush(true);
        }

        internal void Append(byte[] block)
        {
            writer.Write(block.Length);
            writer.Write(block);
            writer.Flush();
            file.Flush(true);
        }

        internal static IReadOnlyList<byte[]> Read(string path, out string map)
        {
            map = string.Empty;
            var blocks = new List<byte[]>();
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            using var reader = new BinaryReader(file, Encoding.UTF8);
            try
            {
                if (reader.ReadUInt32() != Magic || reader.ReadInt32() != CurrentVersion) return blocks;
                map = reader.ReadString();
                while (file.Length - file.Position >= sizeof(int))
                {
                    int length = reader.ReadInt32();
                    if (length <= 0 || length > file.Length - file.Position) break;
                    blocks.Add(reader.ReadBytes(length));
                }
            }
            catch (EndOfStreamException) { return blocks; }
            return blocks;
        }

        public void Dispose() => writer.Dispose();
    }
}
