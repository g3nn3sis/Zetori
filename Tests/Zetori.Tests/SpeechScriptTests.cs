// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Speech;

namespace Zetori.Tests
{
    public sealed class SpeechScriptTests
    {
        private const string TextPath = "C:\\t\\a.txt";
        private const string WavPath = "C:\\t\\a.wav";

        [Fact]
        public void ScriptNeverContainsLineText()
        {
            string script = SpeechScript.Build(TextPath, WavPath, 0);
            Assert.Contains("System.Speech", script);
            Assert.Contains("SetOutputToWaveFile", script);
            Assert.Contains("Get-Content", script);
            Assert.Contains(TextPath, script);
            Assert.Contains(WavPath, script);
            Assert.DoesNotContain("Runners Run", script);
            Assert.Equal(script, SpeechScript.Build(TextPath, WavPath, 0));
        }

        [Fact]
        public void QuotesPathsLiterally()
        {
            string script = SpeechScript.Build("C:\\it's\\$(x).txt", WavPath, 0);
            Assert.Contains("'C:\\it''s\\$(x).txt'", script);
        }

        [Fact]
        public void ClampsRate()
        {
            Assert.Contains("Rate = 10", SpeechScript.Build(TextPath, WavPath, 99));
            Assert.Contains("Rate = -10", SpeechScript.Build(TextPath, WavPath, -99));
            Assert.Contains("Rate = 3", SpeechScript.Build(TextPath, WavPath, 3));
        }
    }
}
