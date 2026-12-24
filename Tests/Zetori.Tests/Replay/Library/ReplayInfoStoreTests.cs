// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Library;
using Zetori.Replay.Storage;

namespace Zetori.Tests.Replay.Library
{
    public sealed class ReplayInfoStoreTests : IDisposable
    {
        private readonly string folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
        private readonly ReplayFiles files;
        private readonly ReplayInfoStore store;

        public ReplayInfoStoreTests()
        {
            files = new ReplayFiles(folder, folder);
            store = new ReplayInfoStore(files);
            File.WriteAllText(files.PathOf("a"), "replay");
        }

        [Fact]
        public void RecordingNewFactsKeepsTheNotes()
        {
            store.Annotate("a", Header(1), notes => notes.Favourite = true, out bool saved);
            store.Record("a", Full(2));

            ReplayInfo info = store.Read("a")!;

            Assert.True(saved);
            Assert.True(info.Notes.Favourite);
            Assert.Equal(2, info.Facts.Length);
        }

        [Fact]
        public void HeaderFactsDoNotReplaceFullFactsOfTheSameFile()
        {
            store.Record("a", Full(1));

            ReplayInfo info = store.Record("a", Header(1));

            Assert.True(info.Facts.Complete);
            Assert.Equal("Forest", store.Read("a")!.Facts.Map);
        }

        [Fact]
        public void HeaderFactsReplaceFullFactsOfAChangedFile()
        {
            store.Record("a", Full(1));

            store.Record("a", Header(2));

            Assert.False(store.Read("a")!.Facts.Complete);
        }

        [Fact]
        public void AnnotatingKeepsTheFactsOnDisk()
        {
            store.Record("a", Full(1));

            store.Annotate("a", Header(1), notes => notes.AddTag("scrim"), out _);

            ReplayInfo info = store.Read("a")!;
            Assert.Equal("Forest", info.Facts.Map);
            Assert.Equal(new[] { "scrim" }, info.Notes.Tags);
        }

        [Fact]
        public void NothingIsWrittenForAReplayThatIsGone()
        {
            File.Delete(files.PathOf("a"));

            store.Record("a", Header(1));
            store.Annotate("a", Header(1), notes => notes.Favourite = true, out bool saved);

            Assert.False(saved);
            Assert.False(files.Exists("a"));
        }

        [Fact]
        public void DetailsFromANewerVersionAreLeftAlone()
        {
            string path = files.PathOf("a", ReplayFiles.InfoExtension);
            SidecarFile.Write(path, ReplayInfoFile.Magic, ReplayInfoFile.FormatVersion + 1, writer => writer.Write(1));
            byte[] original = File.ReadAllBytes(path);

            store.Annotate("a", Header(1), notes => notes.Favourite = true, out bool saved);

            Assert.False(saved);
            Assert.Equal(original, File.ReadAllBytes(path));
        }

        public void Dispose() => Directory.Delete(folder, true);

        private static ReplayFacts Header(long length) =>
            new ReplayFacts(length, 7, 10f, 11, 2, Array.Empty<string>(), string.Empty, false, 0, false);

        private static ReplayFacts Full(long length) =>
            new ReplayFacts(length, 7, 10f, 11, 2, new[] { "A", "B" }, "Forest", true, 3, true);
    }
}
