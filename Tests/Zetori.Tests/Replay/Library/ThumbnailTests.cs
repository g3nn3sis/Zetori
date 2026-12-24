// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Library;
using Zetori.Replay.Storage;

namespace Zetori.Tests.Replay.Library
{
    public sealed class ThumbnailTests : IDisposable
    {
        private readonly string root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
        private readonly ReplayFiles files;
        private readonly ThumbnailStore store;
        private readonly byte[] image = { 1, 2, 3 };

        public ThumbnailTests()
        {
            string replays = Directory.CreateDirectory(Path.Combine(root, "Replays")).FullName;
            files = new ReplayFiles(replays, Path.Combine(root, "Thumbnails"));
            store = new ThumbnailStore(files);
        }

        [Fact]
        public void AWrittenThumbnailIsCurrentUntilTheReplayChanges()
        {
            Record("a");
            Assert.True(store.Write("a", image));
            Assert.True(store.IsCurrent("a"));
            Assert.Equal(image, store.Read("a"));

            File.SetLastWriteTimeUtc(files.PathOf("a"), File.GetLastWriteTimeUtc(files.PathOf("a")).AddMinutes(1));

            Assert.False(store.IsCurrent("a"));
            Assert.Null(store.Read("a"));
        }

        [Fact]
        public void ThumbnailsFollowRenamedAndDuplicatedReplays()
        {
            Record("a");
            store.Write("a", image);

            string copy = files.Duplicate("a");
            Assert.True(files.Rename("a", "b"));

            Assert.True(store.IsCurrent(copy));
            Assert.True(store.IsCurrent("b"));
        }

        [Fact]
        public void NothingIsWrittenForAMissingReplay()
        {
            Assert.False(store.Write("a", image));
            Assert.False(files.Exists("a"));
        }

        [Fact]
        public void RemovingAMissingThumbnailDoesNothing()
        {
            Record("a");
            store.Remove("a");
            store.Write("a", image);

            store.Remove("a");

            Assert.False(store.IsCurrent("a"));
        }

        [Fact]
        public void ANewSavesImageWaitsForTheSave()
        {
            var handoff = new ThumbnailHandoff();
            handoff.Expect("a");

            Assert.Null(handoff.Captured("a", image));
            Assert.Same(image, handoff.Saved("a", true));
            Assert.Null(handoff.Saved("a", true));
        }

        [Fact]
        public void ASaveThatFinishesFirstReleasesTheImageWhenTaken()
        {
            var handoff = new ThumbnailHandoff();
            handoff.Expect("a");

            Assert.Null(handoff.Saved("a", true));
            Assert.Same(image, handoff.Captured("a", image));
        }

        [Fact]
        public void AFailedSaveDropsItsImage()
        {
            var handoff = new ThumbnailHandoff();
            handoff.Expect("a");
            handoff.Captured("a", image);

            Assert.Null(handoff.Saved("a", false));
        }

        [Fact]
        public void AnImageNothingWaitsForIsWrittenAtOnce()
        {
            var handoff = new ThumbnailHandoff();
            handoff.Expect("a");
            handoff.Abandon("a");

            Assert.Null(handoff.Saved("a", true));
            Assert.Same(image, handoff.Captured("a", image));
        }

        [Fact]
        public void TheFallbackIsAMarkedCard()
        {
            byte[] pixels = FallbackThumbnail.Rgba(32, 18);

            Assert.Equal(32 * 18 * 4, pixels.Length);
            Assert.NotEqual(pixels.Take(4), pixels.Skip((9 * 32 + 16) * 4).Take(4));
        }

        public void Dispose() => Directory.Delete(root, true);

        private void Record(string name) => File.WriteAllText(files.PathOf(name), "replay");
    }
}
