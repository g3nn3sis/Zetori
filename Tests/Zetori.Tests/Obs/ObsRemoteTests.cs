// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Obs;

namespace Zetori.Tests.Obs
{
    public sealed class ObsRemoteTests
    {
        [Theory]
        [InlineData("127.0.0.1", "", true)]
        [InlineData("localhost", "", true)]
        [InlineData("192.168.1.20", "", false)]
        [InlineData("192.168.1.20", "192.168.1.20:4455", true)]
        [InlineData("192.168.1.20", "192.168.1.20:4456", false)]
        [InlineData("streaming-pc", "STREAMING-PC:4455", true)]
        public void ARemoteHostNeedsThatExactAddressConfirmed(string host, string confirmed, bool allowed)
        {
            Assert.Equal(allowed, ObsRemote.Allows(ObsEndpoint.Create(host, 4455)!, confirmed));
        }
    }
}
