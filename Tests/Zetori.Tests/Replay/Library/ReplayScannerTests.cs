// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Library;

namespace Zetori.Tests.Replay.Library
{
    public sealed class ReplayScannerTests : IDisposable
    {
        private readonly string folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;

        [Theory]
        [InlineData(".gcpath")]
        [InlineData(".gcpaths")]
        public void CountsBothKindsOfCameraPath(string extension)
        {
            Store("a.gcreplay", 3);
            Store("a" + extension, 2);

            ReplayScanRow row = Assert.Single(ReplayScanner.Scan(folder));

            Assert.True(row.HasCameraPath);
            Assert.Equal(3, row.Length);
            Assert.Equal(5, row.Size);
        }

        [Fact]
        public void SizeCountsOnlyTheReplaysOwnFiles()
        {
            Store("a.gcreplay", 1);
            Store("a.gcinfo", 2);
            Store("a.gcpaths.bak", 4);
            Store("a.gcmix", 8);
            Store("ab.gcinfo", 16);
            Store("a.txt", 32);

            ReplayScanRow row = Assert.Single(ReplayScanner.Scan(folder));

            Assert.Equal("a", row.Name);
            Assert.False(row.HasCameraPath);
            Assert.Equal(15, row.Size);
        }

        [Fact]
        public void ListsNewestFirst()
        {
            Store("old.gcreplay", 1);
            Store("new.gcreplay", 1);
            File.SetLastWriteTimeUtc(Path.Combine(folder, "old.gcreplay"), new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            File.SetLastWriteTimeUtc(Path.Combine(folder, "new.gcreplay"), new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));

            Assert.Equal(new[] { "new", "old" }, ReplayScanner.Scan(folder).Select(row => row.Name));
        }

        [Fact]
        public void MissingFoldersAreEmpty()
        {
            string missing = Path.Combine(folder, "missing");

            Assert.Empty(ReplayScanner.Scan(missing));
            Assert.Equal(0, ReplayScanner.Bytes(missing));
        }

        public void Dispose() => Directory.Delete(folder, true);

        private void Store(string file, int bytes) => File.WriteAllBytes(Path.Combine(folder, file), new byte[bytes]);
    }
}
