// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.CameraPaths.Editing
{
    internal static class TimelineSnapping
    {
        internal static float Snap(float time, float frameRate, IReadOnlyList<float> anchors, float tolerance)
        {
            float closest = tolerance;
            float snapped = float.NaN;
            for (int i = 0; i < anchors.Count; i++)
            {
                float distance = Math.Abs(anchors[i] - time);
                if (distance > closest) continue;
                closest = distance;
                snapped = anchors[i];
            }
            return float.IsNaN(snapped) ? ToFrame(time, frameRate) : snapped;
        }

        internal static float ToFrame(float time, float frameRate) =>
            frameRate <= 0f ? time : (float)(Math.Round(time * (double)frameRate) / frameRate);
    }
}
