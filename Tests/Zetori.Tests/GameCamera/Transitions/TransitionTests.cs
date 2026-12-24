// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.GameCamera.Transitions;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.GameCamera.Transitions
{
    public sealed class TransitionTests
    {
        private static CameraShot At(float x, float yaw = 0f, float fieldOfView = 60f) =>
            new CameraShot(new Float3(x, 0f, 0f), FloatQuaternion.FromEuler(0f, yaw, 0f), fieldOfView);

        [Theory]
        [InlineData((int)TransitionStyle.Linear)]
        [InlineData((int)TransitionStyle.EaseIn)]
        [InlineData((int)TransitionStyle.EaseOut)]
        [InlineData((int)TransitionStyle.EaseInOut)]
        [InlineData((int)TransitionStyle.Smooth)]
        public void EveryCurveRisesFromStartToEndWithoutOvershoot(int style)
        {
            float previous = TransitionCurve.Progress((TransitionStyle)style, 0f);
            Assert.Equal(0f, previous, 5);
            for (int i = 1; i <= 100; i++)
            {
                float next = TransitionCurve.Progress((TransitionStyle)style, i / 100f);
                Assert.InRange(next, previous, 1f);
                previous = next;
            }
            Assert.Equal(1f, previous, 5);
        }

        [Fact]
        public void ABlendEndsExactlyOnItsTarget()
        {
            var blend = new TransitionBlend();
            blend.Begin(At(0f), TransitionStyle.Smooth, 1f);
            CameraShot shot = default;
            for (int i = 0; i < 61; i++) shot = blend.Advance(At(10f, 90f, 80f), 1f / 60f);
            Assert.False(blend.Active);
            Assert.Equal(10f, shot.Position.X);
            Assert.Equal(80f, shot.FieldOfView);
        }

        [Fact]
        public void ABlendFollowsATargetThatMoves()
        {
            var blend = new TransitionBlend();
            blend.Begin(At(0f), TransitionStyle.Linear, 1f);
            blend.Advance(At(10f), 0.5f);
            Assert.Equal(10f, blend.Advance(At(20f), 0f).Position.X, 3);
        }

        [Fact]
        public void AnInterruptionCarriesOnFromWhatIsOnScreen()
        {
            var blend = new TransitionBlend();
            blend.Begin(At(0f), TransitionStyle.Linear, 1f);
            CameraShot shown = blend.Advance(At(10f), 0.3f);
            blend.Begin(shown, TransitionStyle.Linear, 1f);
            Assert.Equal(shown.Position.X, blend.Advance(At(-10f), 0f).Position.X, 3);
        }

        [Theory]
        [InlineData((int)TransitionStyle.Cut, 1f)]
        [InlineData((int)TransitionStyle.Smooth, 0f)]
        public void ACutOrZeroDurationShowsTheTargetAtOnce(int style, float seconds)
        {
            var blend = new TransitionBlend();
            blend.Begin(At(0f), (TransitionStyle)style, seconds);
            Assert.False(blend.Active);
            Assert.Equal(10f, blend.Advance(At(10f), 0.016f).Position.X);
        }

        [Fact]
        public void AFadeHoldsTheOldViewUntilItIsCovered()
        {
            var blend = new TransitionBlend();
            blend.Begin(At(0f), TransitionStyle.Fade, 1f);
            Assert.Equal(0f, blend.Advance(At(10f), 0.4f).Position.X);
            Assert.Equal(0.8f, blend.FadeOpacity, 3);
            Assert.Equal(10f, blend.Advance(At(10f), 0.2f).Position.X);
            Assert.Equal(0.8f, blend.FadeOpacity, 3);
        }

        [Fact]
        public void AFadeInterruptedByAFadeDoesNotFlash()
        {
            var blend = new TransitionBlend();
            blend.Begin(At(0f), TransitionStyle.Fade, 1f);
            blend.Advance(At(10f), 0.7f);
            float covered = blend.FadeOpacity;
            blend.Begin(At(10f), TransitionStyle.Fade, 2f);
            Assert.Equal(covered, blend.FadeOpacity, 3);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(240)]
        public void SmoothingDoesNotDependOnTheFrameRate(int framesPerSecond)
        {
            var smoother = new ShotSmoother();
            smoother.Step(At(0f), 0.5f, 0.5f, 0.5f, 0f);
            CameraShot shot = default;
            for (int i = 0; i < framesPerSecond; i++) shot = smoother.Step(At(10f), 0.5f, 0.5f, 0.5f, 1f / framesPerSecond);
            Assert.Equal(10f * (1f - (float)Math.Exp(-2.0)), shot.Position.X, 2);
        }

        [Fact]
        public void WithoutSmoothingTheTargetIsUsedAsIs()
        {
            var smoother = new ShotSmoother();
            smoother.Step(At(0f), 0f, 0f, 0f, 0.016f);
            Assert.Equal(10f, smoother.Step(At(10f), 0f, 0f, 0f, 0.016f).Position.X);
        }

        [Fact]
        public void AWallPullsTheCameraInAtOnceAndReleasesItGently()
        {
            var clearance = new ClearanceSmoother();
            Assert.Equal(4f, clearance.Step(4f, null, 0.2f, 0.5f, 0.016f));
            Assert.Equal(1.8f, clearance.Step(4f, 2f, 0.2f, 0.5f, 0.016f), 3);
            float released = clearance.Step(4f, null, 0.2f, 0.5f, 0.016f);
            Assert.InRange(released, 1.81f, 2.2f);
            for (int i = 0; i < 600; i++) released = clearance.Step(4f, null, 0.2f, 0.5f, 0.016f);
            Assert.Equal(4f, released);
        }

        [Fact]
        public void ZoomingWithNothingInTheWayIsNotSlowedDown()
        {
            var clearance = new ClearanceSmoother();
            clearance.Step(2f, null, 0.2f, 0.5f, 0.016f);
            Assert.Equal(6f, clearance.Step(6f, null, 0.2f, 0.5f, 0.016f));
            Assert.Equal(1f, clearance.Step(1f, null, 0.2f, 0.5f, 0.016f));
        }
    }
}
