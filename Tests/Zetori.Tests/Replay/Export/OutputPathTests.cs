// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class OutputPathTests
    {
        [Theory]
        [InlineData("Forest run", "Forest run")]
        [InlineData("a/b:c*d", "a_b_c_d")]
        [InlineData("  spaced.  ", "spaced")]
        [InlineData("...", "render")]
        [InlineData("", "render")]
        [InlineData("NUL", "_NUL")]
        [InlineData("com1.take", "_com1.take")]
        [InlineData("COM0rn", "COM0rn")]
        public void SanitisedNamesAreAlwaysAccepted(string name, string expected)
        {
            string sanitised = OutputPath.Sanitise(name);

            Assert.Equal(expected, sanitised);
            Assert.Null(OutputPath.Check(sanitised, RenderFormat.H264));
            Assert.Equal(sanitised, OutputPath.Sanitise(sanitised));
        }

        [Fact]
        public void LongNamesAreShortened() => Assert.Equal(120, OutputPath.Sanitise(new string('a', 400)).Length);

        [Fact]
        public void TheExtensionIsAddedOnce()
        {
            Assert.Equal(@"C:\out\clip.mp4", OutputPath.Target(@"C:\out", "clip", RenderFormat.H264));
            Assert.Equal(@"C:\out\clip.mp4", OutputPath.Target(@"C:\out", "clip.MP4", RenderFormat.H265));
            Assert.Equal(@"C:\out\clip", OutputPath.Target(@"C:\out", "clip", RenderFormat.PngSequence));
        }

        [Fact]
        public void SuggestsTheFirstFreeName()
        {
            var taken = new[] { @"C:\out\clip.mp4", @"C:\out\clip (2).mp4" };

            Assert.Equal("clip (3)", OutputPath.FreeName(@"C:\out", "clip.mp4", RenderFormat.H264, taken.Contains));
            Assert.Equal("new", OutputPath.FreeName(@"C:\out", "new", RenderFormat.H264, taken.Contains));
        }

        [Fact]
        public void NamesTheFilesOfASequence()
        {
            Assert.Equal(@"C:\out\clip\frame_000007.png", OutputPath.FrameFile(@"C:\out\clip", 7));
            Assert.Equal(@"C:\out\clip\audio.wav", OutputPath.SequenceAudio(@"C:\out\clip"));
            Assert.Equal(@"C:\out\clip\frame_000009.png".Length,
                OutputPath.LongestPathLength(@"C:\out\clip", RenderFormat.PngSequence, 10));
        }

        private static string Clip() => System.IO.Path.Combine(
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.IO.Path.GetRandomFileName())).FullName, "clip.mp4");

        [Theory]
        [InlineData(false, false, "clip.mp4")]
        [InlineData(true, true, "clip.mp4")]
        public void PublishesUnderTheWantedName(bool existing, bool overwrite, string expected)
        {
            string target = Clip(), temporary = OutputPath.TemporaryVideo(target);
            if (existing) System.IO.File.WriteAllText(target, "old");
            System.IO.File.WriteAllText(temporary, "new");

            string published = OutputPath.Publish(temporary, target, overwrite);

            Assert.Equal(expected, System.IO.Path.GetFileName(published));
            Assert.Equal("new", System.IO.File.ReadAllText(published));
            Assert.False(System.IO.File.Exists(temporary));
        }

        [Fact]
        public void KeepsAnUnconfirmedFileAndPublishesBesideIt()
        {
            string target = Clip(), temporary = OutputPath.TemporaryVideo(target);
            System.IO.File.WriteAllText(target, "old");
            System.IO.File.WriteAllText(temporary, "new");

            string published = OutputPath.Publish(temporary, target, false);

            Assert.NotEqual(target, published);
            Assert.Equal("old", System.IO.File.ReadAllText(target));
            Assert.Equal("new", System.IO.File.ReadAllText(published));
        }

        [Fact]
        public void KeepsTheRenderWhenTheFileToReplaceIsInUse()
        {
            string target = Clip(), temporary = OutputPath.TemporaryVideo(target);
            System.IO.File.WriteAllText(target, "old");
            System.IO.File.WriteAllText(temporary, "new");

            string published;
            using (System.IO.File.Open(target, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.Read))
                published = OutputPath.Publish(temporary, target, true);

            Assert.NotEqual(target, published);
            Assert.Equal("new", System.IO.File.ReadAllText(published));
        }
    }
}
