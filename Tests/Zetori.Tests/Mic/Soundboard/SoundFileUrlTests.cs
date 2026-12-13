// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Mic.Soundboard;

namespace Zetori.Tests.Mic.Soundboard
{
    public sealed class SoundFileUrlTests
    {
        private const string Folder = @"C:\Games\Gorilla Tag\Zetori\Soundboard\";
        private const string FolderUrl = "file:///C:/Games/Gorilla%20Tag/Zetori/Soundboard/";

        [Theory]
        [InlineData("horn.wav", "horn.wav")]
        [InlineData("air horn.mp3", "air%20horn.mp3")]
        [InlineData("take #2.ogg", "take%20%232.ogg")]
        [InlineData("100% hype.wav", "100%25%20hype.wav")]
        [InlineData("%20 literal.wav", "%2520%20literal.wav")]
        [InlineData("a+b.wav", "a%2Bb.wav")]
        [InlineData("café 音.wav", "caf%C3%A9%20%E9%9F%B3.wav")]
        public void EscapesEveryPartOfTheName(string file, string escaped) => Assert.Equal(FolderUrl + escaped, SoundFileUrl.Of(Folder + file));

        [Theory]
        [InlineData("a+b #1 100% %41 é.wav")]
        [InlineData("mix&match=(x)';.mp3")]
        public void DecodesBackToThePath(string file)
        {
            string url = SoundFileUrl.Of(Folder + file);
            Assert.DoesNotContain("+", url);
            Assert.DoesNotContain("#", url);
            Assert.Equal((Folder + file).Replace('\\', '/'), Uri.UnescapeDataString(url.Substring("file:///".Length)));
        }
    }
}
