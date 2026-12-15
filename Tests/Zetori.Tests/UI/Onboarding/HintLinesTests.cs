// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Onboarding;

namespace Zetori.Tests.UI.Onboarding
{
    public sealed class HintLinesTests
    {
        [Fact]
        public void ShortTextStaysOneLine()
        {
            Assert.Equal(new[] { "Open the panel" }, HintLines.Split("Open the panel", 44));
        }

        [Fact]
        public void LongTextSplitsAtSpaces()
        {
            IReadOnlyList<string> lines = HintLines.Split("one two three four five six", 13);
            Assert.Equal(new[] { "one two three", "four five six" }, lines);
        }

        [Fact]
        public void NoLineExceedsTheLimitWhenWordsFit()
        {
            IReadOnlyList<string> lines = HintLines.Split("Grip a handle on the Zetori panel to move it wherever you like.", 20);
            Assert.All(lines, line => Assert.True(line.Length <= 20));
            Assert.Equal("Grip a handle on the Zetori panel to move it wherever you like.", string.Join(" ", lines));
        }

        [Fact]
        public void OverlongWordStaysWholeOnItsOwnLine()
        {
            IReadOnlyList<string> lines = HintLines.Split("see supercalifragilistic now", 10);
            Assert.Equal(new[] { "see", "supercalifragilistic", "now" }, lines);
        }

        [Fact]
        public void BlankTextHasNoLines()
        {
            Assert.Empty(HintLines.Split("   ", 44));
            Assert.Empty(HintLines.Split(string.Empty, 44));
        }

        [Fact]
        public void RepeatedSpacesProduceNoEmptyLines()
        {
            IReadOnlyList<string> lines = HintLines.Split("a   b    c", 44);
            Assert.Equal(new[] { "a b c" }, lines);
        }
    }
}
