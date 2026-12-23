// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Shaders.Cover;

namespace Zetori.Tests.Zfx.Shaders
{
    public sealed class CoverRefreshTests
    {
        [Fact]
        public void FirstAskIsDue() => Assert.True(Ask(new CoverRefresh(6f, 5f)));

        [Fact]
        public void NothingChangedIsNotDue()
        {
            var refresh = Drawn();
            Assert.False(Ask(refresh, time: 1f));
        }

        [Fact]
        public void MovingSixMetresIsDue()
        {
            var refresh = Drawn();
            Assert.False(Ask(refresh, x: 5.9f));
            Assert.True(Ask(refresh, x: 6.1f));
            Assert.False(Ask(refresh, x: 6.1f));
        }

        [Fact]
        public void SunTurningADegreeIsDue()
        {
            var refresh = Drawn();
            Assert.False(Ask(refresh, degrees: 0.5f, time: 1f));
            Assert.True(Ask(refresh, degrees: 1.5f, time: 1f));
        }

        [Fact]
        public void AFastSunWaitsBetweenMaps()
        {
            var refresh = Drawn();
            Assert.False(Ask(refresh, degrees: 40f, time: 0.1f));
            Assert.True(Ask(refresh, degrees: 40f, time: 0.3f));
        }

        [Fact]
        public void OldMapsAreDueAfterFiveSeconds()
        {
            var refresh = Drawn();
            Assert.False(Ask(refresh, time: 4.9f));
            Assert.True(Ask(refresh, time: 5f));
        }

        [Fact]
        public void SlackStretchesDistanceAndAge()
        {
            var refresh = Drawn();
            Assert.False(refresh.Due(11.9f, 0f, 0f, 0f, 1f, 0f, 9.9f, 2f));
            Assert.True(refresh.Due(12.1f, 0f, 0f, 0f, 1f, 0f, 1f, 2f));
            Assert.True(refresh.Due(12.1f, 0f, 0f, 0f, 1f, 0f, 11f, 2f));
        }

        [Fact]
        public void ForgettingMakesItDue()
        {
            var refresh = Drawn();
            refresh.Forget();
            Assert.True(Ask(refresh));
        }

        private static CoverRefresh Drawn()
        {
            var refresh = new CoverRefresh(6f, 5f);
            Ask(refresh);
            return refresh;
        }

        private static bool Ask(CoverRefresh refresh, float x = 0f, float degrees = 0f, float time = 0f)
        {
            double radians = degrees * Math.PI / 180.0;
            return refresh.Due(x, 0f, 0f, (float)Math.Sin(radians), (float)Math.Cos(radians), 0f, time);
        }
    }
}
