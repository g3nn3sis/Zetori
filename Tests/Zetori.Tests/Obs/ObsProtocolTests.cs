// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Newtonsoft.Json.Linq;
using Xunit;
using Zetori.Obs;

namespace Zetori.Tests.Obs
{
    public sealed class ObsProtocolTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not json")]
        [InlineData("[]")]
        [InlineData("null")]
        [InlineData("{}")]
        [InlineData("{\"op\":0}")]
        [InlineData("{\"d\":{}}")]
        [InlineData("{\"op\":\"0\",\"d\":{}}")]
        [InlineData("{\"op\":0.5,\"d\":{}}")]
        [InlineData("{\"op\":-1,\"d\":{}}")]
        [InlineData("{\"op\":99999999999999999999999,\"d\":{}}")]
        [InlineData("{\"op\":0,\"d\":[]}")]
        [InlineData("{\"op\":0,\"d\":{}} trailing")]
        [InlineData("{\"op\":0,\"d\":{")]
        public void RejectsMalformedMessagesWithoutThrowing(string? text) =>
            Assert.False(ObsProtocol.TryDecode(text, out _, out _));

        [Fact]
        public void RejectsExcessiveNesting()
        {
            string text = "{\"op\":0,\"d\":{\"a\":" + new string('[', 5000) + new string(']', 5000) + "}}";

            Assert.False(ObsProtocol.TryDecode(text, out _, out _));
        }

        [Fact]
        public void KeepsDateLikeNamesAsText()
        {
            Assert.True(ObsProtocol.TryDecode("{\"op\":5,\"d\":{\"sceneName\":\"2026-01-01T10:00:00Z\"}}", out ObsOpCode op, out JObject data));

            Assert.Equal(ObsOpCode.Event, op);
            Assert.Equal("2026-01-01T10:00:00Z", (string)data["sceneName"]!);
        }

        [Theory]
        [InlineData("{}")]
        [InlineData("{\"rpcVersion\":0}")]
        [InlineData("{\"rpcVersion\":1,\"authentication\":{}}")]
        [InlineData("{\"rpcVersion\":1,\"authentication\":{\"salt\":\"a\"}}")]
        [InlineData("{\"rpcVersion\":1,\"authentication\":\"yes\"}")]
        public void RejectsMalformedHello(string data) =>
            Assert.False(ObsProtocol.TryReadHello(JObject.Parse(data), out _, out _));

        [Theory]
        [InlineData("{}")]
        [InlineData("{\"requestType\":\"GetStats\",\"requestId\":\"1\"}")]
        [InlineData("{\"requestType\":\"GetStats\",\"requestStatus\":{\"result\":true,\"code\":100}}")]
        [InlineData("{\"requestType\":\"GetStats\",\"requestId\":1,\"requestStatus\":{\"result\":true,\"code\":100}}")]
        [InlineData("{\"requestType\":\"GetStats\",\"requestId\":\"1\",\"requestStatus\":{\"result\":\"true\",\"code\":100}}")]
        [InlineData("{\"requestType\":\"GetStats\",\"requestId\":\"1\",\"requestStatus\":{\"result\":true}}")]
        public void RejectsMalformedResponses(string data) => Assert.Null(ObsProtocol.ReadResponse(JObject.Parse(data), out _));

        [Fact]
        public void RejectsEventsWithoutAType() => Assert.Null(ObsProtocol.ReadEvent(JObject.Parse("{\"eventData\":{}}")));

        [Fact]
        public void IdentifySubscribesOnlyToTheNeededEvents()
        {
            JObject message = JObject.Parse(ObsProtocol.Identify(null));

            Assert.Equal(1, (int)message["op"]!);
            Assert.Equal(1, (int)message["d"]!["rpcVersion"]!);
            Assert.Equal(1 + 4 + 16 + 64, (int)message["d"]!["eventSubscriptions"]!);
            Assert.Null(message["d"]!["authentication"]);
        }

        [Fact]
        public void RetryableOnlyWhenObsIsNotReady()
        {
            Assert.True(new ObsResponse("GetStats", ObsOutcome.Rejected, 207).Retryable);
            Assert.False(new ObsResponse("GetStats", ObsOutcome.Rejected, 600).Retryable);
        }
    }
}
