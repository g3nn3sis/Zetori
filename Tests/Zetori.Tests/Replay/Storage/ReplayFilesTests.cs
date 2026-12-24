// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Storage;

namespace Zetori.Tests.Replay.Storage
{
    public sealed class ReplayFilesTests : IDisposable
    {
        private readonly string root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
        private readonly string replays;
        private readonly string thumbnails;
        private readonly ReplayFiles files;

        public ReplayFilesTests()
        {
            replays = Directory.CreateDirectory(Path.Combine(root, "Replays")).FullName;
            thumbnails = Directory.CreateDirectory(Path.Combine(root, "Thumbnails")).FullName;
            files = new ReplayFiles(replays, thumbnails);
        }

        [Fact]
        public void ListsEveryFileOfARecording()
        {
            Assert.Equal(new[]
            {
                Path.Combine(replays, "a.gcreplay"),
                Path.Combine(replays, "a.gcpath"),
                Path.Combine(replays, "a.gcpaths"),
                Path.Combine(replays, "a.gcpaths.bak"),
                Path.Combine(replays, "a.gcinfo"),
                Path.Combine(replays, "a.gcmix"),
                Path.Combine(thumbnails, "a.png")
            }, files.All("a"));
        }

        [Fact]
        public void ExistsWhenAnyCompanionDoes()
        {
            Assert.False(files.Exists("a"));
            foreach (string path in files.All("a"))
            {
                File.WriteAllText(path, "x");
                Assert.True(files.Exists("a"));
                File.Delete(path);
            }
        }

        [Fact]
        public void RenameMovesBothFiles()
        {
            Record("old", files.PathOf("old"), files.PathOf("old", ".gcpath"));
            Assert.True(files.Rename("old", "new"));
            Assert.Equal("old.gcreplay", File.ReadAllText(files.PathOf("new")));
            Assert.Equal("old.gcpath", File.ReadAllText(files.PathOf("new", ".gcpath")));
            Assert.False(files.Exists("old"));
        }

        [Fact]
        public void RenameMovesEveryCompanion()
        {
            Record("old", files.All("old"));
            Assert.True(files.Rename("old", "new"));
            Assert.All(files.All("new"), path => Assert.True(File.Exists(path)));
            Assert.False(files.Exists("old"));
        }

        [Fact]
        public void RenameMovesARecordingWithoutACameraPath()
        {
            Record("old", files.PathOf("old"));
            Assert.True(files.Rename("old", "new"));
            Assert.Equal("old.gcreplay", File.ReadAllText(files.PathOf("new")));
            Assert.False(File.Exists(files.PathOf("new", ".gcpath")));
        }

        [Fact]
        public void RenamePreservesUnrelatedCameraPath()
        {
            Record("old", files.PathOf("old"), files.PathOf("old", ".gcpath"));
            File.WriteAllText(files.PathOf("new", ".gcpath"), "other");
            Assert.False(files.Rename("old", "new"));
            Assert.Equal("other", File.ReadAllText(files.PathOf("new", ".gcpath")));
            Assert.Equal("old.gcreplay", File.ReadAllText(files.PathOf("old")));
            Assert.Equal("old.gcpath", File.ReadAllText(files.PathOf("old", ".gcpath")));
        }

        [Fact]
        public void RenameRefusesWhenAnyTargetExists()
        {
            Record("old", files.PathOf("old"));
            foreach (string target in files.All("new"))
            {
                File.WriteAllText(target, "other");
                Assert.False(files.Rename("old", "new"));
                Assert.Equal("other", File.ReadAllText(target));
                Assert.True(File.Exists(files.PathOf("old")));
                File.Delete(target);
            }
        }

        [Fact]
        public void RenameRefusesAMissingRecording()
        {
            Record("old", files.PathOf("old", ".gcpath"));
            Assert.False(files.Rename("old", "new"));
            Assert.True(File.Exists(files.PathOf("old", ".gcpath")));
        }

        [Fact]
        public void RenameChangesOnlyTheCase()
        {
            Record("old", files.All("old"));
            Assert.True(files.Rename("old", "Old"));
            Assert.Equal(new[] { "Old.gcinfo", "Old.gcmix", "Old.gcpath", "Old.gcpaths", "Old.gcpaths.bak", "Old.gcreplay" },
                Directory.GetFiles(replays).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal));
            Assert.Equal("Old.png", Path.GetFileName(Assert.Single(Directory.GetFiles(thumbnails))));
        }

        [Fact]
        public void RenameRollsBackWhenCameraPathCannotMove()
        {
            Record("old", files.PathOf("old"), files.PathOf("old", ".gcpath"));
            using (File.OpenRead(files.PathOf("old", ".gcpath")))
                Assert.ThrowsAny<IOException>(() => files.Rename("old", "new"));
            Assert.Equal("old.gcreplay", File.ReadAllText(files.PathOf("old")));
            Assert.Equal("old.gcpath", File.ReadAllText(files.PathOf("old", ".gcpath")));
            Assert.False(files.Exists("new"));
        }

        [Fact]
        public void RenameRollsBackWhenTheLastFileCannotMove()
        {
            Record("old", files.All("old"));
            using (File.OpenRead(files.ThumbnailOf("old")))
                Assert.ThrowsAny<IOException>(() => files.Rename("old", "new"));
            Assert.All(files.All("old"), path => Assert.True(File.Exists(path)));
            Assert.False(files.Exists("new"));
        }

        [Fact]
        public void DeleteRemovesEveryFile()
        {
            Record("old", files.All("old"));
            Record("kept", files.PathOf("kept"));
            Assert.Empty(files.Delete("old"));
            Assert.False(files.Exists("old"));
            Assert.True(files.Exists("kept"));
        }

        [Fact]
        public void DeleteContinuesPastAFailureAndReportsIt()
        {
            Record("old", files.All("old"));
            string locked = files.PathOf("old", ".gcpath");
            using (File.OpenRead(locked))
            {
                (string item, Exception error) = Assert.Single(files.Delete("old"));
                Assert.Equal(locked, item);
                Assert.IsAssignableFrom<IOException>(error);
            }
            Assert.Equal(new[] { locked }, files.All("old").Where(File.Exists));
        }

        [Fact]
        public void DeleteKeepsCompanionsWhenTheReplayCannotBeDeleted()
        {
            Record("old", files.All("old"));
            using (File.OpenRead(files.PathOf("old")))
            {
                (string item, Exception _) = Assert.Single(files.Delete("old"));
                Assert.Equal(files.PathOf("old"), item);
            }
            Assert.All(files.All("old"), path => Assert.True(File.Exists(path)));
        }

        [Fact]
        public void DeleteWithoutAThumbnailFolderSucceeds()
        {
            Directory.Delete(thumbnails);
            Record("old", files.PathOf("old"));
            Assert.Empty(files.Delete("old"));
            Assert.False(File.Exists(files.PathOf("old")));
        }

        [Fact]
        public void DuplicateCopiesEveryFileUnderTheNextFreeName()
        {
            Record("old", files.All("old"));
            Assert.Equal("old copy", files.Duplicate("old"));
            Assert.Equal("old copy 2", files.Duplicate("old"));
            Assert.Equal("old copy 3", files.Duplicate("old"));
            Assert.All(files.All("old copy 3"), path => Assert.True(File.Exists(path)));
            Assert.Equal("old.gcmix", File.ReadAllText(files.PathOf("old copy", ".gcmix")));
            Assert.All(files.All("old"), path => Assert.True(File.Exists(path)));
        }

        [Fact]
        public void DuplicateNeverOverwritesACompanion()
        {
            Record("old", files.PathOf("old"), files.PathOf("old", ".gcpath"));
            File.WriteAllText(files.PathOf("old copy", ".gcmix"), "other");
            Assert.Equal("old copy 2", files.Duplicate("old"));
            Assert.Equal("other", File.ReadAllText(files.PathOf("old copy", ".gcmix")));
            Assert.False(File.Exists(files.PathOf("old copy")));
        }

        [Fact]
        public void DuplicateRemovesPartialCopiesOnFailure()
        {
            Record("old", files.All("old"));
            using (new FileStream(files.PathOf("old", ".gcmix"), FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.ThrowsAny<IOException>(() => files.Duplicate("old"));
            Assert.False(files.Exists("old copy"));
            Assert.All(files.All("old"), path => Assert.True(File.Exists(path)));
        }

        [Fact]
        public void DuplicateRejectsAMissingRecording() => Assert.Throws<FileNotFoundException>(() => files.Duplicate("old"));

        [Fact]
        public void CopyToTakesTheReplayAndItsCompanionsButNotTheThumbnail()
        {
            string folder = Path.Combine(root, "Exports");
            Record("old", files.All("old"));

            Assert.Equal("old", files.CopyTo("old", folder));

            Assert.Equal(new[] { "old.gcinfo", "old.gcmix", "old.gcpath", "old.gcpaths", "old.gcpaths.bak", "old.gcreplay" },
                Directory.GetFiles(folder).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal));
            Assert.All(files.All("old"), path => Assert.True(File.Exists(path)));
        }

        [Fact]
        public void CopyToNeverOverwritesAnEarlierExport()
        {
            string folder = Directory.CreateDirectory(Path.Combine(root, "Exports")).FullName;
            File.WriteAllText(Path.Combine(folder, "old.gcpath"), "other");
            Record("old", files.PathOf("old"));

            Assert.Equal("old (2)", files.CopyTo("old", folder));
            Assert.Equal("old (3)", files.CopyTo("old", folder));

            Assert.Equal("other", File.ReadAllText(Path.Combine(folder, "old.gcpath")));
            Assert.False(File.Exists(Path.Combine(folder, "old.gcreplay")));
        }

        [Fact]
        public void CopyToRejectsAMissingRecording() =>
            Assert.Throws<FileNotFoundException>(() => files.CopyTo("old", Path.Combine(root, "Exports")));

        [Fact]
        public void MoveInBringsNeighbouringCompanions()
        {
            string outside = Directory.CreateDirectory(Path.Combine(root, "Outside")).FullName;
            string[] extensions = { ".gcreplay", ".gcpath", ".gcpaths", ".gcpaths.bak", ".gcinfo", ".gcmix" };
            Record("shared", extensions.Select(extension => Path.Combine(outside, "shared" + extension)).ToArray());
            Assert.True(files.MoveIn(Path.Combine(outside, "shared.gcreplay"), "shared (2)"));
            Assert.All(extensions, extension => Assert.True(File.Exists(files.PathOf("shared (2)", extension))));
            Assert.Empty(Directory.GetFiles(outside));
        }

        [Fact]
        public void MoveInRefusesATakenName()
        {
            string source = Path.Combine(root, "shared.gcreplay");
            Record("shared", source);
            File.WriteAllText(files.PathOf("shared", ".gcpath"), "other");
            Assert.False(files.MoveIn(source, "shared"));
            Assert.True(File.Exists(source));
            Assert.Equal("other", File.ReadAllText(files.PathOf("shared", ".gcpath")));
        }

        [Fact]
        public void MoveInRollsBackWhenACompanionCannotMove()
        {
            string source = Path.Combine(root, "shared.gcreplay");
            string path = Path.Combine(root, "shared.gcpath");
            Record("shared", source, path);
            using (File.OpenRead(path))
                Assert.ThrowsAny<IOException>(() => files.MoveIn(source, "shared"));
            Assert.True(File.Exists(source));
            Assert.True(File.Exists(path));
            Assert.False(files.Exists("shared"));
        }

        public void Dispose() => Directory.Delete(root, true);

        private static void Record(string name, params string[] paths)
        {
            foreach (string path in paths) File.WriteAllText(path, name + Path.GetExtension(path));
        }
    }
}
