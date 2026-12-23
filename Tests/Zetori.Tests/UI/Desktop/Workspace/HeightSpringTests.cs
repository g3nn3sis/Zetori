// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace;

namespace Zetori.Tests.UI.Desktop.Workspace
{
    public sealed class HeightSpringTests
    {
        [Fact]
        public void HeightSettlesExactlyOnItsTarget()
        {
            float height = 24, velocity = 0;
            for (int i = 0; i < 120; i++) height = HeightSpring.Step(height, ref velocity, 200, 1f / 60, 24);
            Assert.Equal(200f, height);
            Assert.Equal(0f, velocity);
        }

        [Fact]
        public void HeightNeverDropsBelowTheHeader()
        {
            float height = 300, velocity = 0, lowest = height;
            for (int i = 0; i < 120; i++)
            {
                height = HeightSpring.Step(height, ref velocity, 24, 1f / 60, 24);
                lowest = Math.Min(lowest, height);
            }
            Assert.True(lowest >= 24);
            Assert.Equal(24f, height);
        }

        [Fact]
        public void HeightAtRestStaysPutAndZeroTimeChangesNothing()
        {
            float velocity = 0;
            Assert.Equal(50f, HeightSpring.Step(50, ref velocity, 50, 1f / 60, 24));
            velocity = 3;
            Assert.Equal(80f, HeightSpring.Step(80, ref velocity, 200, 0, 24));
            Assert.Equal(3f, velocity);
        }
    }
}
