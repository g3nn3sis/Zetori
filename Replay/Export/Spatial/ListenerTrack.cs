// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Geometry;

namespace Zetori.Replay.Export.Spatial
{
    internal sealed class ListenerTrack
    {
        private readonly MotionTrack positions = new MotionTrack();
        private readonly MotionTrack rightward = new MotionTrack();

        internal bool IsEmpty => positions.Count == 0;

        internal void Add(double time, Float3 position, Float3 right)
        {
            positions.Add(time, position);
            rightward.Add(time, right);
        }

        internal (Float3 Position, Float3 Right) At(double time) => (positions.At(time), rightward.At(time).Normalized);
    }
}
