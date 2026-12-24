// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class FFmpegLocatorTests
    {
        private const string Data = @"C:\Game\Zetori";
        private const string Bundled = @"C:\Game\Zetori\Encoder\ffmpeg.exe";
        private const string Search = @"C:\first;""C:\Program Files\second"";.;relative;C:\bad|entry;";

        private static string? Locate(string? configured, params string[] present) =>
            FFmpegLocator.Locate(configured, Data, Search, present.Contains);

        [Fact]
        public void TheConfiguredPathWinsThenTheDataFolderThenTheSearchPath()
        {
            const string configured = @"D:\tools\ffmpeg.exe";
            const string onPath = @"C:\first\ffmpeg.exe";

            Assert.Equal(configured, Locate(configured, configured, Bundled, onPath));
            Assert.Equal(Bundled, Locate(configured, Bundled, onPath));
            Assert.Equal(onPath, Locate(null, onPath));
        }

        [Fact]
        public void QuotesAroundPathsAreIgnored()
        {
            Assert.Equal(@"D:\my tools\ffmpeg.exe", Locate("\"D:\\my tools\\ffmpeg.exe\"", @"D:\my tools\ffmpeg.exe"));
            Assert.Equal(@"C:\Program Files\second\ffmpeg.exe", Locate(string.Empty, @"C:\Program Files\second\ffmpeg.exe"));
        }

        [Fact]
        public void RelativeAndBrokenEntriesAreNeverChecked()
        {
            var checkedPaths = new List<string>();

            Assert.Null(FFmpegLocator.Locate("ffmpeg.exe", Data, Search, path =>
            {
                checkedPaths.Add(path);
                return false;
            }));
            Assert.Equal(new[] { Bundled, @"C:\first\ffmpeg.exe", @"C:\Program Files\second\ffmpeg.exe" }, checkedPaths);
        }

        [Fact]
        public void AMissingSearchPathIsAllowed() => Assert.Null(FFmpegLocator.Locate(null, Data, null, _ => false));
    }
}
