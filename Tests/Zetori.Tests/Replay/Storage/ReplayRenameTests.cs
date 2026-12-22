// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Storage;

namespace Zetori.Tests.Replay.Storage
{
    public sealed class ReplayRenameTests : IDisposable
    {
        private readonly string folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
        private readonly string source;
        private readonly string target;
        private readonly string camera;
        private readonly string destination;

        public ReplayRenameTests()
        {
            source = Path.Combine(folder, "old.gcreplay");
            target = Path.Combine(folder, "new.gcreplay");
            camera = Path.Combine(folder, "old.gcpath");
            destination = Path.Combine(folder, "new.gcpath");
            File.WriteAllText(source, "recording");
            File.WriteAllText(camera, "path");
        }

        [Fact]
        public void MovesBothFiles()
        {
            Assert.True(ReplayRename.TryMove(source, target, camera, destination));
            Assert.Equal("recording", File.ReadAllText(target));
            Assert.Equal("path", File.ReadAllText(destination));
            Assert.False(File.Exists(source));
            Assert.False(File.Exists(camera));
        }

        [Fact]
        public void MovesARecordingWithoutACameraPath()
        {
            File.Delete(camera);
            Assert.True(ReplayRename.TryMove(source, target, camera, destination));
            Assert.Equal("recording", File.ReadAllText(target));
            Assert.False(File.Exists(destination));
        }

        [Fact]
        public void PreservesUnrelatedCameraPath()
        {
            File.WriteAllText(destination, "other");
            Assert.False(ReplayRename.TryMove(source, target, camera, destination));
            Assert.Equal("other", File.ReadAllText(destination));
            Assert.Equal("recording", File.ReadAllText(source));
            Assert.Equal("path", File.ReadAllText(camera));
        }

        [Fact]
        public void RollsBackWhenCameraPathCannotMove()
        {
            using (File.OpenRead(camera))
                Assert.ThrowsAny<IOException>(() => ReplayRename.TryMove(source, target, camera, destination));
            Assert.Equal("recording", File.ReadAllText(source));
            Assert.Equal("path", File.ReadAllText(camera));
            Assert.False(File.Exists(target));
        }

        public void Dispose() => Directory.Delete(folder, true);
    }
}
