// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Speech;

namespace Zetori.Tests.AutoRef.Speech
{
    public sealed class RecognitionScriptTests
    {
        private const string WavPath = "C:\\t\\a.wav";
        private const string TextPath = "C:\\t\\a.txt";

        [Fact]
        public void RecognizesDictationFromTheWaveFileIntoTheTextFile()
        {
            string script = RecognitionScript.Build(WavPath, TextPath);
            Assert.Contains("System.Speech.Recognition.DictationGrammar", script);
            Assert.Contains("$_.Culture.Name -like 'en*'", script);
            Assert.Contains("$_.Culture.Name -ne 'en-US'", script);
            Assert.Contains($"SetInputToWaveFile('{WavPath}')", script);
            Assert.Contains($"WriteAllText('{TextPath}'", script);
            Assert.Contains("UTF8Encoding($false)", script);
        }

        [Fact]
        public void ExitsWithItsOwnCodeWithoutAnEnglishRecognizer()
        {
            string script = RecognitionScript.Build(WavPath, TextPath);
            Assert.Contains($"exit {RecognitionScript.NoRecognizerExitCode}", script);
        }

        [Fact]
        public void StopsAtTheEndOfInputAndCannotSpinOnSilence()
        {
            string script = RecognitionScript.Build(WavPath, TextPath);
            Assert.Contains("catch [System.InvalidOperationException] { break }", script);
            Assert.Contains("while ($silences -lt ", script);
        }

        [Fact]
        public void QuotesPathsLiterally()
        {
            string script = RecognitionScript.Build("C:\\it's\\$(x).wav", "C:\\o'neil\\`n.txt");
            Assert.Contains("'C:\\it''s\\$(x).wav'", script);
            Assert.Contains("'C:\\o''neil\\`n.txt'", script);
        }

        [Fact]
        public void DoublesTheCurlyQuotesPowerShellAlsoTreatsAsQuotes()
        {
            string script = RecognitionScript.Build("C:\\o\u2019neil\\a.wav", "C:\\\u2018t\u201A\u201B\\a.txt");
            Assert.Contains("'C:\\o\u2019\u2019neil\\a.wav'", script);
            Assert.Contains("'C:\\\u2018\u2018t\u201A\u201A\u201B\u201B\\a.txt'", script);
        }
    }
}
