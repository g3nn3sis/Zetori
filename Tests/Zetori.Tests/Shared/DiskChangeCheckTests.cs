// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Xunit;
using Zetori.Shared;

namespace Zetori.Tests.Shared
{
    [Collection("Time")]
    public sealed class DiskChangeCheckTests : IDisposable
    {
        private readonly string folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        private readonly float startTime = Time.unscaledTime;

        public DiskChangeCheckTests() => Directory.CreateDirectory(folder);

        [Fact]
        public void EveryWatcherReportsTheSameChangeOnce()
        {
            var desktop = new DiskChangeCheck(() => folder);
            var headset = new DiskChangeCheck(() => folder);
            Assert.True(desktop.Changed());
            Assert.True(headset.Changed());

            Directory.SetLastWriteTimeUtc(folder, Directory.GetLastWriteTimeUtc(folder).AddMinutes(1));
            Time.unscaledTime += 2f;
            Assert.True(desktop.Changed());
            Assert.True(headset.Changed());

            Time.unscaledTime += 2f;
            Assert.False(desktop.Changed());
            Assert.False(headset.Changed());
        }

        public void Dispose()
        {
            Time.unscaledTime = startTime;
            Directory.Delete(folder, true);
        }
    }
}
