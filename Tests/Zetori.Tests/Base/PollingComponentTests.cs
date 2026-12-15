// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Base;

namespace Zetori.Tests.Base
{
    public sealed class PollingComponentTests
    {
        private sealed class Watcher : PollingComponent
        {
            internal int Calls { get; private set; }

            internal bool Fail { get; set; }

            protected override float IntervalSeconds => 0.5f;

            protected override string FailureMessage => "Poll failed";

            protected override void Poll()
            {
                Calls++;
                if (Fail) throw new InvalidOperationException();
            }
        }

        [Fact]
        public void RunsImmediatelyAndWaitsTheFullIntervalAfterALateFrame()
        {
            var watcher = new Watcher();
            watcher.Tick(0f);
            watcher.Tick(0.49f);
            Assert.Equal(1, watcher.Calls);
            watcher.Tick(0.5f);
            watcher.Tick(12.25f);
            watcher.Tick(12.5f);
            Assert.Equal(3, watcher.Calls);
            watcher.Tick(12.75f);
            Assert.Equal(4, watcher.Calls);
        }

        [Fact]
        public void FailedPollWaitsForNextIntervalAndDoesNotAffectOtherWatchers()
        {
            var failing = new Watcher { Fail = true };
            var healthy = new Watcher();
            failing.Tick(10f);
            healthy.Tick(10f);
            failing.Tick(10.1f);
            Assert.Equal(1, failing.Calls);
            Assert.Equal(1, healthy.Calls);
            failing.Fail = false;
            failing.Tick(10.5f);
            Assert.Equal(2, failing.Calls);
        }
    }
}
