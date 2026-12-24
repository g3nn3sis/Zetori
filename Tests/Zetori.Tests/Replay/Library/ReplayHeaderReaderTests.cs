// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.IO.Compression;
using System.Text;
using Xunit;
using Zetori.Replay.Library;

namespace Zetori.Tests.Replay.Library
{
    public sealed class ReplayHeaderReaderTests
    {
        private const uint Magic = 0x50524347;

        [Theory]
        [InlineData(11)]
        [InlineData(7)]
        public void ReadsTheHeaderWithoutTheActors(int version)
        {
            using MemoryStream stream = Replay(writer =>
            {
                Header(writer, version, 83.5f);
                writer.Write(1000);
                for (int i = 0; i < 1000; i++)
                {
                    writer.Write((float)i);
                    writer.Write(i);
                    writer.Write(i % 2 == 0);
                }
                writer.Write(700);
                for (int i = 0; i < 700; i++)
                {
                    writer.Write((float)i);
                    writer.Write(1);
                    writer.Write(2);
                    writer.Write(3);
                }
                writer.Write(9);
                writer.Write("an actor that is never decoded");
            });
            Assert.True(ReplayHeaderReader.TryRead(stream, out ReplayHeader header));
            Assert.Equal(83.5f, header.Duration);
            Assert.Equal(version, header.Version);
            Assert.Equal(9, header.PlayerCount);
            Assert.True(stream.CanRead);
        }

        [Fact]
        public void RejectsBytesThatAreNotCompressed()
        {
            AssertRejected(new MemoryStream());
            AssertRejected(new MemoryStream(Encoding.UTF8.GetBytes("not a replay at all")));
            AssertRejected(new MemoryStream(new byte[] { 0x1F, 0x8B, 0x08, 0x00, 0xFF }));
        }

        [Fact]
        public void RejectsAnotherKindOfContent()
        {
            AssertRejected(Replay(writer => writer.Write("some other compressed file")));
            AssertRejected(Replay(writer =>
            {
                writer.Write(0x48544150u);
                writer.Write(11);
            }));
        }

        [Theory]
        [InlineData(8)]
        [InlineData(12)]
        public void RejectsAnUnreadableVersion(int version) => AssertRejected(Replay(writer =>
        {
            Header(writer, version, 1f);
            writer.Write(0);
            writer.Write(0);
            writer.Write(1);
        }));

        [Theory]
        [InlineData(float.NaN)]
        [InlineData(float.PositiveInfinity)]
        [InlineData(-1f)]
        public void RejectsAnImpossibleDuration(float duration) => AssertRejected(Replay(writer =>
        {
            Header(writer, 11, duration);
            writer.Write(0);
            writer.Write(0);
            writer.Write(1);
        }));

        [Theory]
        [InlineData(-1, 0, 0)]
        [InlineData(int.MaxValue, 0, 0)]
        [InlineData(100_000_000, 0, 0)]
        [InlineData(0, -1, 0)]
        [InlineData(0, 100_000_000, 0)]
        [InlineData(0, 0, -1)]
        [InlineData(0, 0, 100_000)]
        public void RejectsAbsurdCounts(int environments, int events, int players) => AssertRejected(Replay(writer =>
        {
            Header(writer, 11, 1f);
            writer.Write(environments);
            writer.Write(events);
            writer.Write(players);
        }));

        [Fact]
        public void RejectsAFileThatStopsEarly()
        {
            AssertRejected(Replay(writer => Header(writer, 11, 1f)));
            AssertRejected(Replay(writer =>
            {
                Header(writer, 11, 1f);
                writer.Write(3);
                writer.Write(1f);
            }));
        }

        private static void AssertRejected(MemoryStream stream)
        {
            using (stream) Assert.False(ReplayHeaderReader.TryRead(stream, out _));
        }

        private static void Header(BinaryWriter writer, int version, float duration)
        {
            writer.Write(Magic);
            writer.Write(version);
            writer.Write(duration);
        }

        private static MemoryStream Replay(Action<BinaryWriter> write)
        {
            var buffer = new MemoryStream();
            using (var zip = new GZipStream(buffer, CompressionMode.Compress, leaveOpen: true))
            using (var writer = new BinaryWriter(zip, Encoding.UTF8))
                write(writer);
            buffer.Position = 0;
            return buffer;
        }
    }
}
