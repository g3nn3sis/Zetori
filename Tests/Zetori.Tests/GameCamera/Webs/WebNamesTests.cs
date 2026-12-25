// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.GameCamera.Webs;

namespace Zetori.Tests.GameCamera.Webs
{
    public sealed class WebNamesTests
    {
        [Fact]
        public void TheFirstWebIsNumberedOne() => Assert.Equal("Cameras 1", WebNames.Free(Array.Empty<string>()));

        [Fact]
        public void ATakenNameIsSkippedWhateverItsCase() => Assert.Equal("Cameras 3", WebNames.Free(new[] { "cameras 1", "Cameras 2", "Stadium" }));

        [Fact]
        public void AGapIsFilledBeforeCountingOn() => Assert.Equal("Cameras 2", WebNames.Free(new[] { "Cameras 1", "Cameras 3" }));
    }
}
