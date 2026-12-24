// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.GameCamera.Framing;
using Zetori.GameCamera.Transitions;

namespace Zetori.Tests.GameCamera.Framing
{
    public sealed class FramingSolverTests
    {
        private const float Window = 16f / 9f;
        private const float FieldOfView = 70f;

        private static (float X, float Y) Project(FrameLens lens, float tangentX, float tangentY)
        {
            float half = (float)Math.Tan(lens.FieldOfView * Math.PI / 360.0);
            return (0.5f + tangentX / (2f * half * lens.Aspect) - lens.ShiftX, 0.5f + tangentY / (2f * half) - lens.ShiftY);
        }

        [Theory]
        [InlineData((int)FramingMode.Crop, 9f / 16f, 1f, 0f, 0f)]
        [InlineData((int)FramingMode.Crop, 4f / 5f, 0.6f, 0.7f, -0.4f)]
        [InlineData((int)FramingMode.Crop, 21f / 9f, 0.8f, -1f, 1f)]
        [InlineData((int)FramingMode.Native, 9f / 16f, 1f, 0.5f, 0f)]
        [InlineData((int)FramingMode.Native, 21f / 9f, 0.75f, -0.3f, 0.9f)]
        [InlineData((int)FramingMode.Native, 1f, 1f, 0f, 0f)]
        public void WhatTheWindowFramesIsWhatGetsExported(int mode, float target, float scale, float offsetX, float offsetY)
        {
            FramingSolution solved = FramingSolver.Solve(FieldOfView, Window, target, (FramingMode)mode, scale, offsetX, offsetY);
            foreach ((float x, float y) in new[] { (0f, 0f), (0.2f, -0.1f), (-0.35f, 0.3f) })
            {
                (float exportedX, float exportedY) = Project(solved.Output, x, y);
                (float windowX, float windowY) = Project(solved.Window, x, y);
                Assert.Equal(exportedX, (windowX - solved.Frame.X) / solved.Frame.Width, 3);
                Assert.Equal(exportedY, (windowY - solved.Frame.Y) / solved.Frame.Height, 3);
            }
        }

        [Theory]
        [InlineData(9f / 16f)]
        [InlineData(1f)]
        [InlineData(21f / 9f)]
        public void ACropNeverLeavesTheSourcePicture(float target)
        {
            FrameRect frame = FramingSolver.Solve(FieldOfView, Window, target, FramingMode.Crop, 1f, 1f, -1f).Frame;
            Assert.InRange(frame.X, -0.0001f, 1f);
            Assert.InRange(frame.Y, -0.0001f, 1f);
            Assert.InRange(frame.X + frame.Width, 0f, 1.0001f);
            Assert.InRange(frame.Y + frame.Height, 0f, 1.0001f);
            Assert.Equal(target, frame.Width * Window / frame.Height, 3);
        }

        [Fact]
        public void TheDisplayShapeWithNoChangesIsTheUntouchedCamera()
        {
            FramingSolution solved = FramingSolver.Solve(FieldOfView, Window, Window, FramingMode.Crop, 1f, 0f, 0f);
            Assert.Equal(FieldOfView, solved.Output.FieldOfView, 3);
            Assert.Equal(0f, solved.Output.ShiftX, 5);
            Assert.Equal(1f, solved.Frame.Width, 5);
        }

        [Theory]
        [InlineData((int)FramingMode.Crop)]
        [InlineData((int)FramingMode.Native)]
        public void CentringASubjectPutsItInTheMiddleWhenThereIsRoom(int mode)
        {
            float offset = FramingSolver.OffsetToCentre(FieldOfView, Window, 9f / 16f, (FramingMode)mode, 1f, 0.2f, horizontal: true);
            FrameLens output = FramingSolver.Solve(FieldOfView, Window, 9f / 16f, (FramingMode)mode, 1f, offset, 0f).Output;
            Assert.Equal(0.5f, Project(output, 0.2f, 0f).X, 3);
        }

        [Fact]
        public void CustomShapesStayWithinSensibleLimits()
        {
            Assert.Equal(2f, AspectRatios.Of(FramingAspect.Custom, Window, 2f, 1f), 5);
            Assert.Equal(AspectRatios.Maximum, AspectRatios.Of(FramingAspect.Custom, Window, 100f, 1f));
            Assert.Equal(Window, AspectRatios.Of(FramingAspect.Custom, Window, 0f, 0f));
        }

        [Fact]
        public void SafeZonesSitInsideTheFrame()
        {
            FrameRect safe = SafeZone.For(SafeZonePreset.TikTok, default).Within(new FrameRect(0.25f, 0f, 0.5f, 1f));
            Assert.InRange(safe.X, 0.25f, 0.75f);
            Assert.InRange(safe.X + safe.Width, 0.25f, 0.75f);
            Assert.Equal(0.19f, safe.Y, 3);
        }

        [Fact]
        public void APictureAlreadyWiderThanTheRatioGetsNoSecondLetterbox()
        {
            Assert.Equal(0f, LetterboxGeometry.BarShare(LetterboxShape.Ratio235, 2.39f, 0f, 0f));
            Assert.Equal((1f - Window / 2.39f) / 2f, LetterboxGeometry.BarShare(LetterboxShape.Ratio239, Window, 0f, 0f), 5);
            Assert.Equal(LetterboxGeometry.MaximumThickness, LetterboxGeometry.BarShare(LetterboxShape.CustomThickness, Window, 0f, 1f));
        }

        [Fact]
        public void LetterboxBarsOpenAndCloseOverTheirDuration()
        {
            var bars = new LetterboxAnimation();
            bars.Step(true, 1f, 0.5f);
            Assert.InRange(bars.Openness(TransitionStyle.EaseInOut), 0.4f, 0.6f);
            bars.Step(true, 1f, 2f);
            Assert.Equal(1f, bars.Openness(TransitionStyle.EaseInOut));
            bars.Step(false, 0f, 0.016f);
            Assert.True(bars.Hidden);
        }

        [Fact]
        public void TheFirstSubjectPositionIsTakenAtOnce()
        {
            var follow = new SubjectFollow();
            follow.Step(0.8f, -0.2f, 0.5f, 0.016f);
            Assert.Equal(0.8f, follow.X);
            follow.Step(0f, 0f, 0.5f, 0.016f);
            Assert.InRange(follow.X, 0.7f, 0.799f);
        }
    }
}
