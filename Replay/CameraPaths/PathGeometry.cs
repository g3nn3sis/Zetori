// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Geometry;

namespace Zetori.Replay.CameraPaths
{
    internal static class PathGeometry
    {
        private const float RollTick = 1.5f;

        internal static List<List<Float3>> Strips(PathTrack track, int detail, int maximumPoints)
        {
            var strips = new List<List<Float3>>();
            IReadOnlyList<PathKeyframe> keys = track.Keyframes;
            if (keys.Count < 2) return strips;
            var evaluator = new PathEvaluator(track);
            int samples = Math.Max(1, Math.Min(detail, maximumPoints / (keys.Count - 1)));
            List<Float3>? strip = null;
            for (int segment = 0; segment < keys.Count - 1; segment++)
            {
                if (keys[segment].Breaks)
                {
                    strip = null;
                    continue;
                }
                if (strip == null)
                {
                    strip = new List<Float3> { evaluator.PositionOn(segment, 0f) };
                    strips.Add(strip);
                }
                for (int sample = 1; sample <= samples; sample++) strip.Add(evaluator.PositionOn(segment, sample / (float)samples));
            }
            return strips;
        }

        internal static Float3[] Frustum(CameraShot shot, float length, float aspect)
        {
            float halfHeight = length * (float)Math.Tan(shot.FieldOfView * Math.PI / 360.0);
            float halfWidth = halfHeight * aspect;
            Float3 Corner(float x, float y) => shot.Position + shot.Rotation.Rotate(new Float3(x, y, length));
            Float3 apex = shot.Position;
            Float3 lowLeft = Corner(-halfWidth, -halfHeight);
            Float3 lowRight = Corner(halfWidth, -halfHeight);
            Float3 highRight = Corner(halfWidth, halfHeight);
            Float3 highLeft = Corner(-halfWidth, halfHeight);
            Float3 up = Corner(0f, halfHeight * RollTick);
            return new[] { apex, lowLeft, lowRight, apex, highRight, highLeft, apex, highLeft, lowLeft, lowRight, highRight, up, highLeft };
        }
    }
}
