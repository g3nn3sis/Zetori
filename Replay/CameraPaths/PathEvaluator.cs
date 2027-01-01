// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;
using Zetori.Shared.Geometry;

namespace Zetori.Replay.CameraPaths
{
    internal sealed class PathEvaluator
    {
        private const int ArcSamples = 32;
        private const float MinimumLength = 1e-4f;
        private const float MinimumSpan = 1e-5f;
        private const float MinimumTurn = 1e-6f;

        private readonly PathTrack track;
        private float[] starts = Array.Empty<float>();
        private float[] lengths = Array.Empty<float>();
        private float[] arcs = Array.Empty<float>();
        private int revision = -1;
        private bool constantSpeed;

        internal PathEvaluator(PathTrack track) => this.track = track;

        internal float Length
        {
            get
            {
                Refresh();
                return lengths.Sum();
            }
        }

        internal bool Loops => track.Loop && track.LoopEnd - track.LoopStart > MinimumSpan;

        private IReadOnlyList<PathKeyframe> Keys => track.Keyframes;

        internal float TrackTime(float time) => Keys.Count == 0 ? time : Keys[0].Time + (time - Keys[0].Time) * track.Speed;

        internal float PlaybackTime(int index)
        {
            Refresh();
            return PlaybackTimeAt(starts[index]);
        }

        internal float PlaybackTimeAt(float trackTime) =>
            Keys.Count == 0 ? trackTime : Keys[0].Time + (trackTime - Keys[0].Time) / track.Speed;

        internal bool TryEvaluate(float time, Func<int, float, Float3?>? targets, out CameraShot shot)
        {
            shot = default;
            if (Keys.Count == 0) return false;
            Refresh();
            float at = Looped(TrackTime(time));
            int last = Keys.Count - 1;
            if (last == 0 || at <= Keys[0].Time) shot = Held(Keys[0], time, targets);
            else if (at >= Keys[last].Time) shot = Held(Keys[last], time, targets);
            else shot = Within(SegmentAt(at), at, time, targets);
            return true;
        }

        internal Float3 PositionOn(int segment, float u)
        {
            PathKeyframe from = Keys[segment];
            PathKeyframe to = Keys[segment + 1];
            Float3 start = from.Shot.Position;
            Float3 end = to.Shot.Position;
            switch (from.Interpolation)
            {
                case PathInterpolation.Hold:
                case PathInterpolation.Cut:
                    return start;
                case PathInterpolation.Linear:
                    return Float3.Lerp(start, end, u);
                case PathInterpolation.Bezier:
                    return PathCurves.Bezier(start, start + from.OutHandle, end + to.InHandle, end, u);
                case PathInterpolation.CatmullRom:
                    Float3 before = Broken(segment) ? start * 2f - end : Keys[segment - 1].Shot.Position;
                    Float3 after = Broken(segment + 1) ? end * 2f - start : Keys[segment + 2].Shot.Position;
                    return PathCurves.Centripetal(before, start, end, after, u);
                default:
                    float span = to.Time - from.Time;
                    return PathCurves.Hermite(start, end, PositionSlope(segment) * span, PositionSlope(segment + 1) * span, u);
            }
        }

        private void Refresh()
        {
            if (revision == track.Revision && constantSpeed == track.ConstantSpeed) return;
            revision = track.Revision;
            constantSpeed = track.ConstantSpeed;
            int segments = Math.Max(0, Keys.Count - 1);
            starts = new float[segments + 1];
            lengths = new float[segments];
            arcs = new float[segments * (ArcSamples + 1)];
            for (int i = 0; i < segments; i++) Measure(i);
            Schedule(segments);
        }

        private void Measure(int segment)
        {
            if (Keys[segment].Breaks) return;
            Float3 previous = PositionOn(segment, 0f);
            float total = 0f;
            for (int sample = 1; sample <= ArcSamples; sample++)
            {
                Float3 next = PositionOn(segment, sample / (float)ArcSamples);
                total += Float3.Distance(previous, next);
                arcs[segment * (ArcSamples + 1) + sample] = total;
                previous = next;
            }
            lengths[segment] = total;
        }

        private void Schedule(int segments)
        {
            if (Keys.Count == 0) return;
            float travel = 0f, duration = 0f;
            for (int i = 0; i < segments; i++)
            {
                if (lengths[i] < MinimumLength) continue;
                travel += lengths[i];
                duration += Span(i);
            }
            starts[0] = Keys[0].Time;
            for (int i = 0; i < segments; i++)
            {
                bool paced = constantSpeed && lengths[i] >= MinimumLength;
                starts[i + 1] = starts[i] + (paced ? duration * lengths[i] / travel : Span(i));
            }
        }

        private float Span(int segment) => Keys[segment + 1].Time - Keys[segment].Time;

        private float Looped(float at)
        {
            if (!Loops || at <= track.LoopEnd) return at;
            return track.LoopStart + (at - track.LoopStart) % (track.LoopEnd - track.LoopStart);
        }

        private int SegmentAt(float at)
        {
            int low = 0, high = starts.Length - 2;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (starts[middle] <= at) low = middle;
                else high = middle - 1;
            }
            return low;
        }

        private CameraShot Held(PathKeyframe keyframe, float time, Func<int, float, Float3?>? targets)
        {
            FloatQuaternion rotation = Aim(keyframe, keyframe.Shot.Position, time, targets) ?? keyframe.Shot.Rotation;
            return new CameraShot(keyframe.Shot.Position, rotation, keyframe.Shot.FieldOfView);
        }

        private CameraShot Within(int segment, float at, float time, Func<int, float, Float3?>? targets)
        {
            PathKeyframe from = Keys[segment];
            PathKeyframe to = Keys[segment + 1];
            if (from.Breaks) return Held(from, time, targets);
            float span = starts[segment + 1] - starts[segment];
            float progress = span > MinimumSpan ? Easing.Clamp01((at - starts[segment]) / span) : 0f;
            float u = constantSpeed && lengths[segment] >= MinimumLength ? AlongArc(segment, progress) : PathCurves.Ease(from.Easing, progress);
            Float3 position = PositionOn(segment, u);
            return new CameraShot(position, Rotation(segment, u, position, time, targets), FieldOfView(segment, u));
        }

        private float AlongArc(int segment, float fraction)
        {
            int offset = segment * (ArcSamples + 1);
            float wanted = fraction * lengths[segment];
            int sample = 1;
            while (sample < ArcSamples && arcs[offset + sample] < wanted) sample++;
            float before = arcs[offset + sample - 1];
            float step = arcs[offset + sample] - before;
            return (sample - 1 + (step > 0f ? Easing.Clamp01((wanted - before) / step) : 0f)) / ArcSamples;
        }

        private bool Broken(int index) =>
            index <= 0 || index >= Keys.Count - 1 || Keys[index - 1].Breaks || Keys[index].Breaks;

        private Float3 PositionSlope(int index)
        {
            if (Broken(index)) return Float3.Zero;
            PathKeyframe before = Keys[index - 1], after = Keys[index + 1];
            float span = after.Time - before.Time;
            return span > MinimumSpan ? (after.Shot.Position - before.Shot.Position) * (Keys[index].Smoothing / span) : Float3.Zero;
        }

        private float LensSlope(int index)
        {
            if (Broken(index)) return 0f;
            PathKeyframe before = Keys[index - 1], here = Keys[index], after = Keys[index + 1];
            float span = after.Time - before.Time;
            if (span <= MinimumSpan) return 0f;
            float slope = (after.Shot.FieldOfView - before.Shot.FieldOfView) / span * here.Smoothing;
            return PathCurves.MonotoneSlope(
                slope,
                (here.Shot.FieldOfView - before.Shot.FieldOfView) / Math.Max(MinimumSpan, here.Time - before.Time),
                (after.Shot.FieldOfView - here.Shot.FieldOfView) / Math.Max(MinimumSpan, after.Time - here.Time));
        }

        private float FieldOfView(int segment, float u)
        {
            PathKeyframe from = Keys[segment], to = Keys[segment + 1];
            if (from.Interpolation == PathInterpolation.Linear) return Easing.Lerp(from.Shot.FieldOfView, to.Shot.FieldOfView, u);
            float span = to.Time - from.Time;
            return PathCurves.Hermite(from.Shot.FieldOfView, to.Shot.FieldOfView, LensSlope(segment) * span, LensSlope(segment + 1) * span, u);
        }

        private FloatQuaternion Rotation(int segment, float u, Float3 position, float time, Func<int, float, Float3?>? targets)
        {
            PathKeyframe from = Keys[segment], to = Keys[segment + 1];
            FloatQuaternion? leaving = Aim(from, position, time, targets);
            FloatQuaternion? arriving = Aim(to, position, time, targets);
            if (leaving != null || arriving != null)
                return FloatQuaternion.Slerp(leaving ?? from.Shot.Rotation, arriving ?? to.Shot.Rotation, u);
            return from.Interpolation == PathInterpolation.Linear
                ? FloatQuaternion.Slerp(from.Shot.Rotation, to.Shot.Rotation, u)
                : Curved(segment, u);
        }

        private FloatQuaternion Curved(int segment, float u)
        {
            FloatQuaternion from = Keys[segment].Shot.Rotation;
            FloatQuaternion to = Nearest(from, Keys[segment + 1].Shot.Rotation);
            float span = Span(segment);
            FloatQuaternion leaving = RotationSlope(segment, from);
            FloatQuaternion arriving = RotationSlope(segment + 1, to);
            var turned = new FloatQuaternion(
                PathCurves.Hermite(from.X, to.X, leaving.X * span, arriving.X * span, u),
                PathCurves.Hermite(from.Y, to.Y, leaving.Y * span, arriving.Y * span, u),
                PathCurves.Hermite(from.Z, to.Z, leaving.Z * span, arriving.Z * span, u),
                PathCurves.Hermite(from.W, to.W, leaving.W * span, arriving.W * span, u));
            return FloatQuaternion.Dot(turned, turned) < MinimumTurn ? FloatQuaternion.Slerp(from, to, u) : turned.Normalized;
        }

        private FloatQuaternion RotationSlope(int index, FloatQuaternion here)
        {
            if (Broken(index)) return default;
            float span = Keys[index + 1].Time - Keys[index - 1].Time;
            if (span <= MinimumSpan) return default;
            FloatQuaternion before = Nearest(here, Keys[index - 1].Shot.Rotation);
            FloatQuaternion after = Nearest(here, Keys[index + 1].Shot.Rotation);
            float scale = Keys[index].Smoothing / span;
            return new FloatQuaternion(
                (after.X - before.X) * scale, (after.Y - before.Y) * scale, (after.Z - before.Z) * scale, (after.W - before.W) * scale);
        }

        private static FloatQuaternion Nearest(FloatQuaternion reference, FloatQuaternion rotation) =>
            FloatQuaternion.Dot(reference, rotation) < 0f ? rotation.Negated : rotation;

        private static FloatQuaternion? Aim(PathKeyframe keyframe, Float3 position, float time, Func<int, float, Float3?>? targets)
        {
            if (keyframe.LookAtActor == PathKeyframe.NoTarget || targets?.Invoke(keyframe.LookAtActor, time) is not { } target) return null;
            Float3 toward = target + keyframe.LookAtOffset - position;
            if (toward.Length < MinimumLength) return null;
            float roll = keyframe.Shot.Rotation.ToEuler().Z;
            return FloatQuaternion.LookRotation(toward, Float3.Up) * FloatQuaternion.FromEuler(0f, 0f, roll);
        }
    }
}
