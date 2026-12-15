// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Base;

namespace Zetori.Tests.Base
{
    public sealed class ObjectComponentTests
    {
        private sealed class Feature : ObjectComponent
        {
            internal int Calls { get; private set; }

            internal bool Fail { get; set; }

            internal void Quit() => OnApplicationQuit();

            internal void Destroy() => OnDestroy();

            protected override void OnShutdown()
            {
                Calls++;
                if (Fail) throw new InvalidOperationException();
            }
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ShutdownRunsOnceRegardlessOfCallbackOrder(bool quitFirst)
        {
            var feature = new Feature();
            if (quitFirst) feature.Quit();
            feature.Destroy();
            Assert.Equal(1, feature.Calls);
            feature.Quit();
            Assert.Equal(1, feature.Calls);
        }

        [Fact]
        public void FailedCleanupIsNotRepeatedDuringDestruction()
        {
            var feature = new Feature { Fail = true };
            Assert.Throws<InvalidOperationException>(feature.Quit);
            feature.Destroy();
            Assert.Equal(1, feature.Calls);
        }
    }
}
