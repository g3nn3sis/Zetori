// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Geometry;

namespace Zetori.Replay.CameraPaths
{
    internal static class PathSlice
    {
        private const float MinimumPeriod = 0.1f;

        internal static PathTrack Of(PathTrack track, float from, float to)
        {
            var slice = new PathTrack(track.Name);
            if (track.IsEmpty || to <= from) return slice;
            PathTrack once = track.Clone(track.Name);
            once.Loop = false;
            var evaluator = new PathEvaluator(once);
            bool loops = new PathEvaluator(track).Loops;
            float loopStart = evaluator.PlaybackTimeAt(track.LoopStart);
            float loopEnd = evaluator.PlaybackTimeAt(track.LoopEnd);
            float period = loopEnd - loopStart;
            bool repeats = loops && period >= MinimumPeriod;
            AddShot(slice, once, evaluator, loops && from >= loopEnd ? loopStart + (from - loopStart) % period : from, 0f);
            for (int i = 0; i < once.Keyframes.Count; i++)
            {
                float at = evaluator.PlaybackTime(i);
                if (loops && at > loopEnd) break;
                bool repeated = repeats && at > loopStart && at < loopEnd;
                for (float occurrence = at; occurrence < to - PathTrack.ReplaceWindow; occurrence += period)
                {
                    if (occurrence > from + PathTrack.ReplaceWindow) slice.Insert(once.Keyframes[i], occurrence - from);
                    if (!repeated) break;
                }
            }
            for (float wrap = loopEnd; repeats && wrap < to; wrap += period)
            {
                if (wrap <= from) continue;
                AddShot(slice, once, evaluator, loopEnd, wrap - from).Interpolation = PathInterpolation.Cut;
                AddShot(slice, once, evaluator, loopStart, wrap - from);
            }
            AddShot(slice, once, evaluator, loops && to > loopEnd ? loopEnd - (period - (to - loopStart) % period) % period : to, to - from);
            return slice;
        }

        private static PathKeyframe AddShot(PathTrack slice, PathTrack track, PathEvaluator evaluator, float time, float shifted)
        {
            evaluator.TryEvaluate(time, null, out CameraShot shot);
            int governing = 0;
            while (governing + 1 < track.Keyframes.Count && evaluator.PlaybackTime(governing + 1) <= time) governing++;
            PathKeyframe added = slice.Insert(track.Keyframes[governing], shifted);
            added.Shot = shot;
            return added;
        }
    }
}
