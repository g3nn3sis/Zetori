// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.IO.Compression;
using Xunit;
using Zetori.Replay.Library;
using Zetori.Replay.Storage;

namespace Zetori.Tests.Replay.Library
{
    public sealed class ReplayIndexerTests : IDisposable
    {
        private readonly string path = Path.GetTempFileName();

        [Fact]
        public void ReadsHeaderFactsFromAReplayFile()
        {
            using (var zip = new GZipStream(File.Create(path), CompressionMode.Compress))
            using (var writer = new BinaryWriter(zip))
            {
                writer.Write(ReplayFormat.Magic);
                writer.Write(ReplayFormat.CurrentVersion);
                writer.Write(42.5f);
                writer.Write(0);
                writer.Write(0);
                writer.Write(4);
            }

            ReplayFacts facts = ReplayIndexer.Read(path, 100, 200)!;

            Assert.True(facts.Matches(100, 200));
            Assert.Equal(42.5f, facts.Duration);
            Assert.Equal(4, facts.PlayerCount);
            Assert.Equal(ReplayFormat.CurrentVersion, facts.Version);
            Assert.False(facts.Complete);
        }

        [Fact]
        public void UnreadableFilesGiveNoFacts()
        {
            File.WriteAllText(path, "not a replay");

            Assert.Null(ReplayIndexer.Read(path, 100, 200));
        }

        public void Dispose() => File.Delete(path);
    }
}
