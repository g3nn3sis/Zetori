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
            var evaluator = new PathEvaluator(track);
            AddBoundary(slice, track, evaluator, from, 0f);
            float period = track.Loop ? (track.LoopEnd - track.LoopStart) / track.Speed : 0f;
            for (int i = 0; i < track.Keyframes.Count; i++)
            {
                PathKeyframe keyframe = track.Keyframes[i];
                float at = evaluator.PlaybackTime(i);
                bool repeats = period >= MinimumPeriod && keyframe.Time > track.LoopStart && keyframe.Time <= track.LoopEnd;
                for (float occurrence = at; occurrence < to - PathTrack.ReplaceWindow; occurrence += period)
                {
                    if (occurrence > from + PathTrack.ReplaceWindow) slice.Insert(keyframe, occurrence - from);
                    if (!repeats) break;
                }
            }
            AddBoundary(slice, track, evaluator, to, to - from);
            return slice;
        }

        private static void AddBoundary(PathTrack slice, PathTrack track, PathEvaluator evaluator, float time, float shifted)
        {
            if (!evaluator.TryEvaluate(time, null, out CameraShot shot)) return;
            int governing = 0;
            while (governing + 1 < track.Keyframes.Count && evaluator.PlaybackTime(governing + 1) <= time) governing++;
            PathKeyframe boundary = track.Keyframes[governing].Copy(track.Keyframes[governing].Id);
            boundary.Shot = shot;
            slice.Insert(boundary, shifted);
        }
    }
}
