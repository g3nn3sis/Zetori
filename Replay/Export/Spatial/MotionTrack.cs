// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Geometry;

namespace Zetori.Replay.Export.Spatial
{
    internal sealed class MotionTrack
    {
        private readonly List<double> times = new List<double>();
        private readonly List<Float3> positions = new List<Float3>();

        internal int Count => times.Count;

        internal void Add(double time, Float3 position)
        {
            if (times.Count > 0 && time <= times[times.Count - 1]) return;
            times.Add(time);
            positions.Add(position);
        }

        internal Float3 At(double time)
        {
            if (times.Count == 0) return Float3.Zero;
            int found = times.BinarySearch(time);
            if (found >= 0) return positions[found];
            int after = ~found;
            if (after == 0) return positions[0];
            if (after == times.Count) return positions[after - 1];
            float share = (float)((time - times[after - 1]) / (times[after] - times[after - 1]));
            return Float3.Lerp(positions[after - 1], positions[after], share);
        }
    }
}
