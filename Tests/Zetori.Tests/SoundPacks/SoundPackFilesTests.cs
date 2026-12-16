// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.SoundPacks;

namespace Zetori.Tests.SoundPacks
{
    public sealed class SoundPackFilesTests : IDisposable
    {
        private readonly string root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;

        [Fact]
        public void DiscoveryKeepsDefaultsFirstAndTracksPacksByName()
        {
            Directory.CreateDirectory(Path.Combine(root, "Soft"));
            Directory.CreateDirectory(Path.Combine(root, "Eight Bit"));
            Directory.CreateDirectory(Path.Combine(root, SoundPackFiles.Arcade));
            File.WriteAllText(Path.Combine(root, "README.txt"), "notes");
            string[] names = SoundPackFiles.Discover(root);
            Assert.Equal(new[] { SoundPackFiles.Original, SoundPackFiles.Arcade, "Eight Bit", "Soft" }, names);
            Assert.Equal(0, SoundPackFiles.Selection(names, string.Empty));
            Assert.Equal(2, SoundPackFiles.Selection(names, "EIGHT BIT"));
            Assert.Equal(-1, SoundPackFiles.Selection(names, "Deleted"));
        }

        [Fact]
        public void ReadUsesOnlyKnownEffectsAndChoosesOneFormatPerEffect()
        {
            string folder = Directory.CreateDirectory(Path.Combine(root, "Moon")).FullName;
            foreach (string file in new[] { "Tag.mp3", "Tag.ogg", "Tag.wav", "Tap.mp3", "Rain.ogg", "RoundStart.wav.bak", "Intro.wav" })
                File.WriteAllText(Path.Combine(folder, file), "sample");
            var clips = SoundPackFiles.Read(root, "moon").ToDictionary(entry => entry.Cue, entry => Path.GetFileName(entry.File));
            Assert.Equal(3, clips.Count);
            Assert.Equal("Tag.wav", clips[PackCue.Tag]);
            Assert.Equal("Tap.mp3", clips[PackCue.Tap]);
            Assert.Equal("Rain.ogg", clips[PackCue.Rain]);
        }

        [Fact]
        public void ConfigNamesCannotReferenceArbitraryFolders()
        {
            string folder = Directory.CreateDirectory(Path.Combine(root, "Music", "Nested")).FullName;
            File.WriteAllText(Path.Combine(folder, "Tap.wav"), "sample");
            Assert.Empty(SoundPackFiles.Read(root, folder));
            Assert.Empty(SoundPackFiles.Read(root, Path.Combine("Music", "Nested")));
            Assert.Empty(SoundPackFiles.Read(root, Path.Combine("..", Path.GetFileName(root), "Music", "Nested")));
        }

        public void Dispose() => Directory.Delete(root, true);
    }
}
