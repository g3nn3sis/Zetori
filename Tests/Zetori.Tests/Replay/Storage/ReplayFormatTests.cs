// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using Xunit;
using Zetori.Replay.Storage;

namespace Zetori.Tests.Replay.Storage
{
    public sealed class ReplayFormatTests
    {
        [Theory]
        [InlineData(7, true)]
        [InlineData(8, false)]
        [InlineData(9, true)]
        [InlineData(10, true)]
        [InlineData(11, true)]
        [InlineData(12, false)]
        public void KnowsTheReadableVersions(int version, bool readable) => Assert.Equal(readable, ReplayFormat.CanRead(version));

        [Fact]
        public void ExplainsAnUnreadableVersion()
        {
            var error = Assert.Throws<InvalidDataException>(() => ReadVersion(0x50524347, 8));
            Assert.Equal("Replay format 8 is from another Zetori version and cannot be played; record it again.", error.Message);
        }

        [Fact]
        public void RejectsAnotherKindOfFile()
        {
            var error = Assert.Throws<InvalidDataException>(() => ReadVersion(0x48544150, 11));
            Assert.Equal("Not a Zetori replay.", error.Message);
        }

        private static int ReadVersion(uint magic, int version)
        {
            var buffer = new MemoryStream();
            using (var writer = new BinaryWriter(buffer, Encoding.UTF8, leaveOpen: true))
            {
                writer.Write(magic);
                writer.Write(version);
            }
            buffer.Position = 0;
            using var reader = new BinaryReader(buffer, Encoding.UTF8);
            return ReplayFormat.ReadVersion(reader);
        }
    }
}
