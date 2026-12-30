// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Storage;

namespace Zetori.Tests.Replay.Storage
{
    public sealed class JournalFileTests : IDisposable
    {
        private readonly string folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        private readonly string path;

        public JournalFileTests()
        {
            path = Path.Combine(folder, "a" + JournalFile.Extension);
            using var journal = new JournalFile(path, "forest");
            journal.Append(new byte[] { 1, 2, 3 });
            journal.Append(new byte[] { 4, 5 });
        }

        [Fact]
        public void ReturnsEveryBlockInOrder()
        {
            IReadOnlyList<byte[]> blocks = JournalFile.Read(path, out string map);
            Assert.Equal("forest", map);
            Assert.Equal(new[] { new byte[] { 1, 2, 3 }, new byte[] { 4, 5 } }, blocks);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(5)]
        public void ABlockCutOffWhileWritingIsLeftOut(int missing)
        {
            using (var file = new FileStream(path, FileMode.Open)) file.SetLength(file.Length - missing);
            Assert.Equal(new[] { new byte[] { 1, 2, 3 } }, JournalFile.Read(path, out _));
        }

        [Fact]
        public void AnUnfinishedHeaderHoldsNothing()
        {
            using (var file = new FileStream(path, FileMode.Open)) file.SetLength(6);
            Assert.Empty(JournalFile.Read(path, out _));
        }

        [Fact]
        public void AJournalStillBeingWrittenCannotBeRead()
        {
            string open = Path.Combine(folder, "b" + JournalFile.Extension);
            using var journal = new JournalFile(open, string.Empty);
            Assert.ThrowsAny<IOException>(() => JournalFile.Read(open, out _));
        }

        public void Dispose() => Directory.Delete(folder, true);
    }
}
