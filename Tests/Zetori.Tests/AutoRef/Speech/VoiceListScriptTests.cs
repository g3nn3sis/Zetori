// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Speech;

namespace Zetori.Tests.AutoRef.Speech
{
    public sealed class VoiceListScriptTests
    {
        [Fact]
        public void ScriptListsVoicesToTheQuotedPath()
        {
            string script = VoiceListScript.Build("C:\\it's.txt");

            Assert.Contains("AllVoices", script);
            Assert.Contains("'C:\\it''s.txt'", script);
        }

        [Fact]
        public void ParsesNameAndLanguage()
        {
            var voices = VoiceListScript.Parse("Microsoft George\ten-GB\r\nMicrosoft Hazel\ten-GB\r\n");

            Assert.Equal(new[] { "Microsoft George", "Microsoft Hazel" }, voices.Select(voice => voice.Name));
            Assert.Equal(new[] { "en-GB", "en-GB" }, voices.Select(voice => voice.Language));
        }

        [Fact]
        public void SkipsJunkAndDuplicates()
        {
            var voices = VoiceListScript.Parse("\r\nWARNING: something\r\n\ten-US\r\nMicrosoft David\ten-US\r\n\r\nMicrosoft David\ten-US\r\n");

            Assert.Equal("Microsoft David", Assert.Single(voices).Name);
            Assert.Empty(VoiceListScript.Parse(string.Empty));
        }
    }
}
