// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.InGame.Companions.Figures;

namespace Zetori.Tests.UI.InGame.Companions.Figures
{
    public sealed class FigureSpinTests
    {
        private const float Frame = 1f / 72f;

        private static void Run(FigureSpin spin, float seconds)
        {
            for (float t = 0f; t < seconds; t += Frame) spin.Step(Frame);
        }

        [Fact]
        public void SwipingTurnsTheSurfaceWithTheFinger()
        {
            var spin = new FigureSpin();
            spin.Drag(0.1f, 0.4f, Frame);
            Assert.InRange(spin.Degrees, -14.4f, -14.2f);
        }

        [Fact]
        public void KeepsTurningAfterAFlickThenFacesForwardAgain()
        {
            var spin = new FigureSpin();
            for (int i = 0; i < 10; i++)
            {
                spin.Drag(0.05f, 0.4f, Frame);
                spin.Step(Frame);
            }
            float released = spin.Degrees;
            Run(spin, 0.3f);
            Assert.True(spin.Degrees < released);
            Run(spin, 8f);
            Assert.True(spin.Resting);
            Assert.Equal(0f, spin.Degrees);
        }

        [Fact]
        public void AFigureThatDoesNotReturnStaysTurnedUntilToldToFace()
        {
            var spin = new FigureSpin(false);
            spin.Drag(0.4f, 0.4f, Frame);
            Run(spin, 10f);
            float turned = spin.Degrees;
            Assert.True(turned < -50f);
            Run(spin, 1f);
            Assert.Equal(turned, spin.Degrees, 1);
            spin.Face();
            Run(spin, 4f);
            Assert.Equal(0f, spin.Degrees);
        }

        [Fact]
        public void DraggingAgainStopsTheTurnToTheFront()
        {
            var spin = new FigureSpin(false);
            spin.Drag(0.4f, 0.4f, Frame);
            spin.Face();
            spin.Drag(0.1f, 0.4f, Frame);
            Run(spin, 10f);
            Assert.True(spin.Degrees < -50f);
        }

        [Fact]
        public void TwirlsOnceAndEndsWhereItStarted()
        {
            var spin = new FigureSpin();
            spin.Twirl();
            Assert.Equal(360f, spin.Degrees);
            Run(spin, 0.4f);
            Assert.InRange(spin.Degrees, 1f, 200f);
            Run(spin, 1f);
            Assert.Equal(0f, spin.Degrees);
        }
    }
}
