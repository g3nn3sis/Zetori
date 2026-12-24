// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export.Spatial;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.Replay.Export.Spatial
{
    public sealed class MotionTrackTests
    {
        [Fact]
        public void PositionsAreInterpolatedAndHeldAtTheEnds()
        {
            var track = new MotionTrack();
            track.Add(1.0, new Float3(0f, 0f, 0f));
            track.Add(2.0, new Float3(4f, 0f, 0f));

            Assert.Equal(0f, track.At(0.0).X);
            Assert.Equal(1f, track.At(1.25).X, 4);
            Assert.Equal(4f, track.At(9.0).X);
        }

        [Fact]
        public void ASampleThatGoesBackInTimeIsIgnored()
        {
            var track = new MotionTrack();
            track.Add(1.0, new Float3(1f, 0f, 0f));
            track.Add(0.5, new Float3(9f, 0f, 0f));

            Assert.Equal(1, track.Count);
        }

        [Fact]
        public void TheListenerKeepsAUnitRightVectorWhileTurning()
        {
            var listener = new ListenerTrack();
            listener.Add(0.0, Float3.Zero, new Float3(1f, 0f, 0f));
            listener.Add(1.0, Float3.Zero, new Float3(0f, 0f, 1f));

            (_, Float3 right) = listener.At(0.5);

            Assert.Equal(1f, right.Length, 4);
        }
    }
}
