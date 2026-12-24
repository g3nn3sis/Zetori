// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class ExportPathsTests : IDisposable
    {
        private readonly string folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;

        private string Saved => Path.Combine(folder, "Export", "Paths.txt");

        [Fact]
        public void KeepsBothPathsAcrossASave()
        {
            new ExportPaths { Encoder = @"C:\Tools\ffmpeg.exe", Output = @"D:\Videos = mine" }.Save(Saved);

            ExportPaths loaded = ExportPaths.Load(Saved);

            Assert.Equal((@"C:\Tools\ffmpeg.exe", @"D:\Videos = mine"), (loaded.Encoder, loaded.Output));
        }

        [Fact]
        public void AMissingFileGivesEmptyPaths()
        {
            ExportPaths loaded = ExportPaths.Load(Saved);

            Assert.Equal((string.Empty, string.Empty), (loaded.Encoder, loaded.Output));
        }

        public void Dispose() => Directory.Delete(folder, recursive: true);

        [Fact]
        public void FallsBackToTheGivenFolderUntilOneIsChosen()
        {
            var paths = new ExportPaths();

            Assert.Equal(@"C:\Videos", paths.OutputOr(@"C:\Videos"));
            paths.Output = @"D:\Clips";
            Assert.Equal(@"D:\Clips", paths.OutputOr(@"C:\Videos"));
        }
    }
}
