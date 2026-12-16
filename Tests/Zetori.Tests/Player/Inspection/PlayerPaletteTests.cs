// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Player.Inspection;

namespace Zetori.Tests.Player.Inspection
{
    public sealed class PlayerPaletteTests : IDisposable
    {
        private readonly string folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        private string FilePath => Path.Combine(folder, "PlayerColours.txt");

        [Fact]
        public void SaveAndRemovePersistWithoutDuplicateColours()
        {
            var palette = new PlayerPalette(FilePath);
            Assert.Empty(palette.Colours);
            Assert.True(palette.Save("10a0FF"));
            Assert.True(palette.Save("010203"));
            Assert.False(palette.Save("10A0FF"));
            Assert.Equal(new[] { "10A0FF", "010203" }, new PlayerPalette(FilePath).Colours);
            palette.Remove("10a0ff");
            Assert.Equal(new[] { "010203" }, new PlayerPalette(FilePath).Colours);
        }

        [Fact]
        public void InvalidLinesAreIgnoredAndCapacityDoesNotDisplaceFavourites()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllLines(FilePath, new[] { "abc", "00ff00", "NotHex", " 00FF00 ", "0", "1234567" });
            var palette = new PlayerPalette(FilePath);
            Assert.Equal(new[] { "00FF00" }, palette.Colours);
            Assert.False(palette.Save("00ZZ00"));
            for (int i = 0; i < 11; i++) Assert.True(palette.Save(i.ToString("X6")));
            Assert.True(palette.Full);
            Assert.False(palette.Save("FFFFFF"));
            Assert.Equal(palette.Colours, new PlayerPalette(FilePath).Colours);
        }

        [Fact]
        public void FailedWriteDoesNotChangeMemoryAndCanBeRetried()
        {
            var palette = new PlayerPalette(FilePath);
            Assert.True(palette.Save("FF00FF"));
            using (File.OpenRead(FilePath))
            {
                Assert.False(palette.Save("000000"));
                Assert.NotEmpty(palette.Status);
                Assert.Equal(new[] { "FF00FF" }, palette.Colours);
            }
            Assert.True(palette.Save("000000"));
            Assert.Empty(palette.Status);
        }

        public void Dispose()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }
}
