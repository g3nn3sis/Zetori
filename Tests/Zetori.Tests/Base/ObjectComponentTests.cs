// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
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

            internal void Watch(ConfigEntry<int> entry, Action changed) => WatchSetting(entry, changed);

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

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ShutdownDetachesOnlyTheStoppedFeaturesSettings(bool fail)
        {
            string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            var config = new ConfigFile(path, false) { SaveOnConfigSet = false };
            var first = config.Bind("Test", "First", 0);
            var second = config.Bind("Test", "Second", 0);
            var feature = new Feature { Fail = fail };
            var other = new Feature();
            int changes = 0;
            int otherChanges = 0;
            feature.Watch(first, () => changes++);
            feature.Watch(second, () => changes++);
            other.Watch(first, () => otherChanges++);
            first.Value++;
            second.Value++;
            Assert.Equal(2, changes);
            if (fail) Assert.Throws<InvalidOperationException>(feature.Quit);
            else feature.Destroy();
            feature.Watch(first, () => changes++);
            first.Value++;
            second.Value++;
            Assert.Equal(2, changes);
            Assert.Equal(2, otherChanges);
            other.Destroy();
        }
    }
}
