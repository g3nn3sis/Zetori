// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Obs;

namespace Zetori.Tests.Obs
{
    public sealed class ObsEndpointTests
    {
        [Theory]
        [InlineData("127.0.0.1", "127.0.0.1", 4455)]
        [InlineData("127.0.0.1:4456", "127.0.0.1", 4456)]
        [InlineData("localhost:1", "localhost", 1)]
        [InlineData("studio-pc.lan:65535", "studio-pc.lan", 65535)]
        [InlineData("::1", "::1", 4455)]
        [InlineData("[::1]", "::1", 4455)]
        [InlineData("[fe80::1]:4460", "fe80::1", 4460)]
        public void ParsesHostsAndPorts(string text, string host, int port)
        {
            ObsEndpoint? endpoint = ObsEndpoint.Parse(text);

            Assert.NotNull(endpoint);
            Assert.Equal(host, endpoint!.Host);
            Assert.Equal(port, endpoint.Port);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("ws://127.0.0.1")]
        [InlineData("ws://127.0.0.1:4455")]
        [InlineData("127.0.0.1/path")]
        [InlineData("127.0.0.1:4455/")]
        [InlineData("user@localhost")]
        [InlineData("user:secret@localhost:4455")]
        [InlineData("local host")]
        [InlineData(" localhost")]
        [InlineData("localhost ")]
        [InlineData("localhost:")]
        [InlineData("localhost:0")]
        [InlineData("localhost:65536")]
        [InlineData("localhost:-1")]
        [InlineData("localhost:abc")]
        [InlineData(":4455")]
        [InlineData("127.1")]
        [InlineData("256.0.0.1")]
        [InlineData("127.0.0.01")]
        [InlineData("1.2.3.4.5")]
        [InlineData("[127.0.0.1]")]
        [InlineData("[::1]x")]
        [InlineData("[::1]:80]")]
        [InlineData("fe80::1%3")]
        [InlineData("host?query")]
        [InlineData("host#fragment")]
        public void RejectsAnythingThatIsNotAHostAndPort(string? text) => Assert.Null(ObsEndpoint.Parse(text));

        [Theory]
        [InlineData("localhost", true)]
        [InlineData("LocalHost", true)]
        [InlineData("127.0.0.1", true)]
        [InlineData("127.255.255.254", true)]
        [InlineData("::1", true)]
        [InlineData("0:0:0:0:0:0:0:1", true)]
        [InlineData("128.0.0.1", false)]
        [InlineData("0.0.0.0", false)]
        [InlineData("192.168.1.20", false)]
        [InlineData("::", false)]
        [InlineData("::ffff:127.0.0.1", false)]
        [InlineData("localhost.example.com", false)]
        [InlineData("127.0.0.1.example.com", false)]
        public void OnlyKnownLoopbackNamesAreLocal(string host, bool loopback) =>
            Assert.Equal(loopback, ObsEndpoint.Create(host, ObsEndpoint.DefaultPort)!.IsLoopback);

        [Fact]
        public void BuildsWebSocketAddresses()
        {
            Assert.Equal("ws://127.0.0.1:4455/", ObsEndpoint.Default.Uri.AbsoluteUri);
            Assert.True(ObsEndpoint.Default.IsLoopback);
            ObsEndpoint bracketed = ObsEndpoint.Create("::1", 4470)!;
            Assert.Equal("ws", bracketed.Uri.Scheme);
            Assert.StartsWith("[", bracketed.Uri.Host);
            Assert.Equal(4470, bracketed.Uri.Port);
            Assert.Equal("[::1]:4470", bracketed.ToString());
            Assert.Equal("::1", ObsEndpoint.Parse(bracketed.ToString())!.Host);
        }
    }
}
