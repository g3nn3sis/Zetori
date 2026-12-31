// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Base;

namespace Zetori.Tests.Base
{
    public sealed class InfectionCheckTests
    {
        [Theory]
        [InlineData("Harmony.PatchInfo.bin")]
        [InlineData("harmony.patchinfo.bin")]
        public void FindsTheVirusAmongOwnResources(string virus) =>
            Assert.True(InfectionCheck.HasVirusResource(new[] { "Zetori.Icons.zetori.png", virus }));

        [Fact]
        public void AcceptsOwnResources() =>
            Assert.False(InfectionCheck.HasVirusResource(new[] { "Zetori.Icons.zetori.png", "Zetori.Shaders.zetori.shaders", "Zetori.DiscordRPC.dll" }));

        [Fact]
        public void AcceptsAnAssemblyWithoutResources() =>
            Assert.False(InfectionCheck.HasVirusResource(Array.Empty<string>()));
    }
}
