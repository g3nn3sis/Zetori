// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Player.Local;

namespace Zetori.Tests.Player.Local
{
    public sealed class ColorDialTests
    {
        private readonly List<(float R, float G, float B)> previews = new();
        private readonly List<(float R, float G, float B)> sent = new();

        private ColorDial Create() => new ColorDial((r, g, b) => previews.Add((r, g, b)), (r, g, b) => sent.Add((r, g, b)));

        [Fact]
        public void ReadsColorsAsTheGamesDigits()
        {
            ColorDial dial = Create();
            dial.Read(1f, 5f / 9f, float.NaN);
            Assert.Equal(9, dial[0]);
            Assert.Equal(5, dial[1]);
            Assert.Equal(0, dial[2]);
        }

        [Fact]
        public void PreviewsEveryStepButSendsOnceItSettles()
        {
            ColorDial dial = Create();
            dial.Read(0f, 0f, 0f);
            for (int digit = 1; digit <= 6; digit++) dial.Turn(0, digit, digit * 0.05f);
            Assert.Equal(6, previews.Count);
            dial.Tick(0.4f);
            Assert.Empty(sent);
            dial.Tick(1f);
            dial.Tick(2f);
            Assert.Equal(new[] { (6f / 9f, 0f, 0f) }, sent);
        }

        [Fact]
        public void KeepsAPendingChoiceUntilItIsSent()
        {
            ColorDial dial = Create();
            dial.Turn(1, 4, 0f);
            dial.Read(1f, 1f, 1f);
            Assert.Equal(4, dial[1]);
            dial.Flush();
            Assert.Single(sent);
            dial.Read(1f, 1f, 1f);
            Assert.Equal(9, dial[1]);
        }

        [Fact]
        public void TurningToTheSameDigitDoesNothing()
        {
            ColorDial dial = Create();
            dial.Turn(2, 0, 0f);
            dial.Flush();
            Assert.Empty(previews);
            Assert.Empty(sent);
        }

        [Fact]
        public void DigitsStayWithinTheGamesRange()
        {
            ColorDial dial = Create();
            dial.Turn(0, 40, 0f);
            Assert.Equal(9, dial[0]);
            dial.Turn(0, -3, 0f);
            Assert.Equal(0, dial[0]);
        }
    }
}
