// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Speech;

namespace Zetori.Tests.AutoRef.Speech
{
    public sealed class SpeechScriptTests
    {
        private const string TextPath = "C:\\t\\a.txt";
        private const string WavPath = "C:\\t\\a.wav";

        [Fact]
        public void ScriptNeverContainsLineText()
        {
            string script = Build();
            Assert.Contains("Windows.Media.SpeechSynthesis", script);
            Assert.Contains("$_.Gender -eq 'Male'", script);
            Assert.Contains("Get-Content", script);
            Assert.Contains(TextPath, script);
            Assert.Contains(WavPath, script);
            Assert.DoesNotContain("Runners Run", script);
            Assert.Equal(script, Build());
        }

        [Fact]
        public void QuotesPathsLiterally()
        {
            string script = SpeechScript.Build("C:\\it's\\$(x).txt", WavPath, Style());
            Assert.Contains("'C:\\it''s\\$(x).txt'", script);
        }

        [Fact]
        public void ClampsRate()
        {
            Assert.Contains("SpeakingRate = 3", Build(rate: 99));
            Assert.Contains("SpeakingRate = 0.5", Build(rate: -99));
            Assert.Contains("SpeakingRate = 1\r\n", Build(rate: 0));
        }

        [Fact]
        public void DefaultStyleAddsNoVoiceOrPitch()
        {
            string script = Build();
            Assert.DoesNotContain("DisplayName", script);
            Assert.DoesNotContain("AudioPitch", script);
        }

        [Fact]
        public void ChosenVoiceIsQuotedLiterally()
        {
            string script = Build(voice: "a'; Remove-Item x; '");
            int male = script.IndexOf("if ($male) { $synthesizer.Voice = $male }", StringComparison.Ordinal);
            int lookup = script.IndexOf("$_.DisplayName -eq 'a''; Remove-Item x; '''", StringComparison.Ordinal);
            int assign = script.IndexOf("if ($chosen) { $synthesizer.Voice = $chosen }", StringComparison.Ordinal);

            Assert.True(male >= 0);
            Assert.True(lookup > male);
            Assert.True(assign > lookup);
        }

        [Fact]
        public void PitchIsSetOnlyWhereSupported()
        {
            Assert.Contains("try { $synthesizer.Options.AudioPitch = 1.2 } catch { }", Build(pitch: 1.2f));
        }

        [Fact]
        public void ClampsPitch()
        {
            Assert.Contains("AudioPitch = 1.5", Build(pitch: 9f));
            Assert.Contains("AudioPitch = 0.5", Build(pitch: -1f));
            Assert.DoesNotContain("AudioPitch", Build(pitch: float.NaN));
        }

        private static VoiceStyle Style(string voice = "", int rate = 0, float pitch = 1f) => new VoiceStyle(voice, rate, pitch, VoiceEffect.None);

        private static string Build(string voice = "", int rate = 0, float pitch = 1f) => SpeechScript.Build(TextPath, WavPath, Style(voice, rate, pitch));
    }
}
