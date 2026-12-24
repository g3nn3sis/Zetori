// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.CameraPaths;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.Replay.CameraPaths
{
    public sealed class PathEvaluatorTests
    {
        private static CameraShot At(float x, float y = 0f, float yaw = 0f, float fieldOfView = 60f) =>
            new CameraShot(new Float3(x, y, 0f), FloatQuaternion.FromEuler(0f, yaw, 0f), fieldOfView);

        private static PathTrack Track(PathInterpolation interpolation, params (float Time, CameraShot Shot)[] keys)
        {
            var track = new PathTrack("test");
            foreach ((float time, CameraShot shot) in keys) track.Add(time, shot).Interpolation = interpolation;
            track.Changed();
            return track;
        }

        private static CameraShot Sample(PathTrack track, float time, Func<int, float, Float3?>? targets = null)
        {
            Assert.True(new PathEvaluator(track).TryEvaluate(time, targets, out CameraShot shot));
            return shot;
        }

        [Fact]
        public void AnEmptyPathHasNoShotAndASingleKeyframeIsHeld()
        {
            Assert.False(new PathEvaluator(new PathTrack("empty")).TryEvaluate(1f, null, out _));
            PathTrack one = Track(PathInterpolation.Smooth, (2f, At(5f)));
            Assert.Equal(5f, Sample(one, 0f).Position.X);
            Assert.Equal(5f, Sample(one, 100f).Position.X);
        }

        [Theory]
        [InlineData((int)PathInterpolation.Smooth)]
        [InlineData((int)PathInterpolation.Linear)]
        [InlineData((int)PathInterpolation.CatmullRom)]
        [InlineData((int)PathInterpolation.Bezier)]
        public void EveryMovingCurvePassesThroughItsKeyframes(int interpolation)
        {
            PathTrack track = Track((PathInterpolation)interpolation, (0f, At(0f)), (1f, At(2f, 3f)), (3f, At(6f, 1f)), (4f, At(7f)));
            foreach (PathKeyframe keyframe in track.Keyframes)
            {
                CameraShot shot = Sample(track, keyframe.Time);
                Assert.Equal(keyframe.Shot.Position.X, shot.Position.X, 3);
                Assert.Equal(keyframe.Shot.Position.Y, shot.Position.Y, 3);
            }
        }

        [Theory]
        [InlineData((int)PathInterpolation.Hold)]
        [InlineData((int)PathInterpolation.Cut)]
        public void AHeldSegmentStaysStillUntilTheNextKeyframe(int interpolation)
        {
            PathTrack track = Track((PathInterpolation)interpolation, (0f, At(0f)), (2f, At(10f)));
            Assert.Equal(0f, Sample(track, 1.99f).Position.X);
            Assert.Equal(10f, Sample(track, 2f).Position.X);
        }

        [Fact]
        public void TheZoomNeverOvershootsItsKeyframes()
        {
            PathTrack track = Track(PathInterpolation.Smooth,
                (0f, At(0f, fieldOfView: 90f)), (1f, At(1f, fieldOfView: 30f)), (5f, At(2f, fieldOfView: 30f)), (6f, At(3f, fieldOfView: 80f)));
            var evaluator = new PathEvaluator(track);
            for (int i = 0; i <= 600; i++)
            {
                Assert.True(evaluator.TryEvaluate(i / 100f, null, out CameraShot shot));
                Assert.InRange(shot.FieldOfView, 29.999f, 90.001f);
            }
        }

        [Fact]
        public void ConstantSpeedCoversEqualDistancesInEqualTime()
        {
            PathTrack track = Track(PathInterpolation.Linear, (0f, At(0f)), (9f, At(1f)), (10f, At(10f)));
            track.ConstantSpeed = true;
            Assert.Equal(2f, Sample(track, 2f).Position.X, 2);
            Assert.Equal(7f, Sample(track, 7f).Position.X, 2);
        }

        [Fact]
        public void PathSpeedRunsThroughThePathSooner()
        {
            PathTrack track = Track(PathInterpolation.Linear, (1f, At(0f)), (5f, At(8f)));
            track.Speed = 2f;
            Assert.Equal(4f, Sample(track, 2f).Position.X, 3);
            Assert.Equal(8f, Sample(track, 3f).Position.X, 3);
        }

        [Fact]
        public void ALoopRepeatsItsSegment()
        {
            PathTrack track = Track(PathInterpolation.Linear, (0f, At(0f)), (10f, At(10f)));
            track.Loop = true;
            track.LoopStart = 2f;
            track.LoopEnd = 4f;
            Assert.Equal(3f, Sample(track, 7f).Position.X, 3);
        }

        [Fact]
        public void SeekingAnywhereGivesTheSameShotAsPlayingThere()
        {
            PathTrack track = Track(PathInterpolation.CatmullRom, (0f, At(0f)), (1f, At(2f, 3f, 120f)), (3f, At(2f, 3f, -150f)), (4f, At(7f)));
            var playing = new PathEvaluator(track);
            for (int i = 0; i <= 250; i++) playing.TryEvaluate(i / 100f, null, out _);
            Assert.True(playing.TryEvaluate(2.5f, null, out CameraShot played));
            CameraShot sought = Sample(track, 2.5f);
            Assert.Equal(played.Position, sought.Position);
            Assert.Equal(played.Rotation, sought.Rotation);
        }

        [Fact]
        public void DuplicatePositionsAndTimesStayFinite()
        {
            PathTrack track = Track(PathInterpolation.CatmullRom, (0f, At(1f)), (1f, At(1f)), (2f, At(1f)), (3f, At(2f)));
            track.Keyframes[1].Time = 0f;
            track.Changed();
            track.ConstantSpeed = true;
            var evaluator = new PathEvaluator(track);
            for (int i = 0; i <= 30; i++)
            {
                Assert.True(evaluator.TryEvaluate(i / 10f, null, out CameraShot shot));
                Assert.True(shot.Position.IsFinite);
            }
        }

        [Fact]
        public void ATargetIsFollowedAndAMissingOneFallsBackToTheKeyframe()
        {
            PathTrack track = Track(PathInterpolation.Smooth, (0f, At(0f, yaw: 180f)), (2f, At(0f, yaw: 180f)));
            foreach (PathKeyframe keyframe in track.Keyframes) keyframe.LookAtActor = 4;
            Float3 aimed = Sample(track, 1f, (actor, time) => new Float3(time * 10f, 0f, 0f)).Rotation.Forward;
            Assert.Equal(1f, aimed.X, 3);
            Assert.Equal(-1f, Sample(track, 1f, (actor, time) => null).Rotation.Forward.Z, 3);
        }

        [Fact]
        public void EditingTheTrackRebuildsTheSchedule()
        {
            PathTrack track = Track(PathInterpolation.Linear, (0f, At(0f)), (2f, At(2f)));
            var evaluator = new PathEvaluator(track);
            evaluator.TryEvaluate(1f, null, out _);
            track.Add(4f, At(10f));
            Assert.True(evaluator.TryEvaluate(3f, null, out CameraShot shot));
            Assert.Equal(6f, shot.Position.X, 3);
        }
    }
}
