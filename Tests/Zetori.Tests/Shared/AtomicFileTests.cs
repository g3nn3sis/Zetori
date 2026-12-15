// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using FluxUI.Storage;

namespace Zetori.Tests.Shared
{
    public sealed class AtomicFileTests : IDisposable
    {
        private readonly string folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;

        [Fact]
        public void FailedWritePreservesOriginalAndRemovesPartialFile()
        {
            string path = Path.Combine(folder, "saved");
            File.WriteAllText(path, "original");
            Assert.Throws<InvalidDataException>(() => AtomicFile.Write(path, file =>
            {
                file.WriteByte(1);
                throw new InvalidDataException();
            }));
            Assert.Equal("original", File.ReadAllText(path));
            Assert.Single(Directory.GetFiles(folder));
        }

        [Fact]
        public void ConcurrentCreateCannotOverwriteAnUnconfirmedSave()
        {
            string path = Path.Combine(folder, "saved");
            Assert.False(AtomicFile.Write(path, file =>
            {
                file.WriteByte(1);
                Assert.True(AtomicFile.Write(path, other => other.WriteByte(2), false));
            }, false));
            Assert.Equal(new byte[] { 2 }, File.ReadAllBytes(path));
            Assert.Single(Directory.GetFiles(folder));
        }

        [Fact]
        public void FailedCommitRemovesTemporaryFile()
        {
            string path = Path.Combine(folder, "locked");
            File.WriteAllText(path, "original");
            using (File.OpenRead(path))
                Assert.ThrowsAny<IOException>(() => AtomicFile.Write(path, file => file.WriteByte(1)));
            Assert.Equal("original", File.ReadAllText(path));
            Assert.Single(Directory.GetFiles(folder));
        }

        public void Dispose() => Directory.Delete(folder, true);
    }
}
