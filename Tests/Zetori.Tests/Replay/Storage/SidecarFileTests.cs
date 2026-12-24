// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Storage;

namespace Zetori.Tests.Replay.Storage
{
    public sealed class SidecarFileTests : IDisposable
    {
        private const uint Magic = 0x54534554;

        private readonly string folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
        private readonly string path;

        public SidecarFileTests() => path = Path.Combine(folder, "a.gctest");

        [Fact]
        public void RoundTripsAndReportsTheFileVersion()
        {
            Assert.True(SidecarFile.Write(path, Magic, 1, writer =>
            {
                writer.Write(42);
                writer.Write("forest");
            }));
            int number = 0;
            string text = string.Empty;
            int version = 0;
            Assert.Equal(SidecarState.Loaded, SidecarFile.Read(path, Magic, 3, (reader, found) =>
            {
                version = found;
                number = reader.ReadInt32();
                text = reader.ReadString();
            }));
            Assert.Equal(1, version);
            Assert.Equal(42, number);
            Assert.Equal("forest", text);
        }

        [Fact]
        public void CreatesTheParentDirectory()
        {
            string nested = Path.Combine(folder, "one", "two", "a.gctest");
            Assert.True(SidecarFile.Write(nested, Magic, 1, writer => writer.Write(1)));
            Assert.Equal(SidecarState.Loaded, ReadNumber(nested));
        }

        [Fact]
        public void AMissingFileIsNotRead() =>
            Assert.Equal(SidecarState.Missing, SidecarFile.Read(path, Magic, 1, (_, _) => Assert.Fail("Nothing to read.")));

        [Fact]
        public void AnotherMagicNumberIsDamaged()
        {
            Assert.True(SidecarFile.Write(path, Magic + 1, 1, writer => writer.Write(1)));
            Assert.Equal(SidecarState.Damaged, ReadNumber(path));
        }

        [Fact]
        public void EveryTruncationIsDamaged()
        {
            Assert.True(SidecarFile.Write(path, Magic, 1, writer => writer.Write(1234567)));
            byte[] whole = File.ReadAllBytes(path);
            for (int length = 0; length < whole.Length; length++)
            {
                File.WriteAllBytes(path, whole.Take(length).ToArray());
                Assert.Equal(SidecarState.Damaged, ReadNumber(path));
            }
        }

        [Fact]
        public void AChangedByteIsDamaged()
        {
            Assert.True(SidecarFile.Write(path, Magic, 1, writer => writer.Write(1234567)));
            byte[] content = File.ReadAllBytes(path);
            content[content.Length - 1] ^= 0x40;
            File.WriteAllBytes(path, content);
            Assert.Equal(SidecarState.Damaged, ReadNumber(path));
        }

        [Fact]
        public void ContentTheReaderRejectsIsDamaged()
        {
            Assert.True(SidecarFile.Write(path, Magic, 1, writer => writer.Write(-1)));
            Assert.Equal(SidecarState.Damaged, SidecarFile.Read(path, Magic, 1, (reader, _) => ReplayCount.Read(reader)));
            Assert.Equal(SidecarState.Damaged, SidecarFile.Read(path, Magic, 1, (reader, _) => reader.ReadInt64()));
        }

        [Fact]
        public void ANewerVersionIsReportedAndNeverOverwritten()
        {
            Assert.True(SidecarFile.Write(path, Magic, 2, writer => writer.Write(7)));
            byte[] newer = File.ReadAllBytes(path);
            Assert.Equal(SidecarState.Newer, ReadNumber(path));
            Assert.False(SidecarFile.Write(path, Magic, 1, writer => writer.Write(1)));
            Assert.Equal(newer, File.ReadAllBytes(path));
            Assert.False(File.Exists(path + ".bad"));
        }

        [Fact]
        public void ADamagedFileIsKeptAsideBeforeWriting()
        {
            File.WriteAllText(path + ".bad", "older");
            File.WriteAllText(path, "damaged content");
            Assert.True(SidecarFile.Write(path, Magic, 1, writer => writer.Write(1)));
            Assert.Equal("damaged content", File.ReadAllText(path + ".bad"));
            Assert.Equal(SidecarState.Loaded, ReadNumber(path));
        }

        [Fact]
        public void ContentTheCheckRejectsIsKeptAside()
        {
            Assert.True(SidecarFile.Write(path, Magic, 1, writer => writer.Write(-1)));
            byte[] rejected = File.ReadAllBytes(path);
            Assert.True(SidecarFile.Write(path, Magic, 1, writer => writer.Write(1), (reader, _) => ReplayCount.Read(reader)));
            Assert.Equal(rejected, File.ReadAllBytes(path + ".bad"));
        }

        [Fact]
        public void AnIntactFileIsReplacedWithoutABadCopy()
        {
            Assert.True(SidecarFile.Write(path, Magic, 1, writer => writer.Write(1)));
            Assert.True(SidecarFile.Write(path, Magic, 1, writer => writer.Write(2)));
            Assert.Equal(new[] { path }, Directory.GetFiles(folder));
        }

        [Fact]
        public void AFailedWriteLeavesTheExistingFileAlone()
        {
            File.WriteAllText(path, "damaged content");
            Assert.Throws<InvalidOperationException>(() => SidecarFile.Write(path, Magic, 1, _ => throw new InvalidOperationException()));
            Assert.Equal("damaged content", File.ReadAllText(path));
            Assert.Equal(new[] { path }, Directory.GetFiles(folder));
        }

        public void Dispose() => Directory.Delete(folder, true);

        private static SidecarState ReadNumber(string file) => SidecarFile.Read(file, Magic, 1, (reader, _) => reader.ReadInt32());
    }
}
