// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Newtonsoft.Json.Linq;
using Xunit;
using Zetori.Obs;

namespace Zetori.Tests.Obs
{
    public sealed class ObsClientTests : IDisposable
    {
        private readonly FakeObsTransport transport = new FakeObsTransport();
        private readonly ObsInbox inbox = new ObsInbox();
        private readonly ManualDelay delay = new ManualDelay();
        private readonly ObsClient client;

        public ObsClientTests() => client = new ObsClient(transport, inbox, delay.Delay);

        public void Dispose() => client.Dispose();

        [Fact]
        public async Task IdentifiesWithoutAuthenticationWhenNoneIsAsked()
        {
            var asked = false;
            transport.Push(ObsServerMessages.Hello());
            transport.Push(ObsServerMessages.Identified());

            ObsFailure failure = await client.ConnectAsync(ObsEndpoint.Default.Uri, () =>
            {
                asked = true;
                return "unused";
            }, CancellationToken.None);

            Assert.Equal(ObsFailure.None, failure);
            Assert.False(asked);
            Assert.Equal(ObsEndpoint.Default.Uri, transport.ConnectedTo);
            JObject identify = Assert.Single(transport.Sent);
            Assert.Null(identify["d"]!["authentication"]);
        }

        [Fact]
        public async Task AnswersTheAuthenticationChallenge()
        {
            transport.Push(ObsServerMessages.Hello(true));
            transport.Push(ObsServerMessages.Identified());

            ObsFailure failure = await client.ConnectAsync(ObsEndpoint.Default.Uri, () => "hunter2", CancellationToken.None);

            Assert.Equal(ObsFailure.None, failure);
            JObject identify = Assert.Single(transport.Sent);
            Assert.Equal(ObsAuthentication.Create("hunter2", ObsServerMessages.Salt, ObsServerMessages.Challenge),
                (string)identify["d"]!["authentication"]!);
            Assert.DoesNotContain("hunter2", identify.ToString());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task StopsWhenARequiredPasswordIsMissing(string? password)
        {
            transport.Push(ObsServerMessages.Hello(true));

            ObsFailure failure = await client.ConnectAsync(ObsEndpoint.Default.Uri, () => password, CancellationToken.None);

            Assert.Equal(ObsFailure.PasswordRequired, failure);
            Assert.Empty(transport.Sent);
        }

        [Theory]
        [InlineData(4009, "AuthenticationFailed")]
        [InlineData(4010, "UnsupportedVersion")]
        [InlineData(4011, "SessionInvalidated")]
        [InlineData(1001, "ConnectionLost")]
        public async Task ReportsWhyObsClosedTheHandshake(int code, string expected)
        {
            transport.Push(ObsServerMessages.Hello(true));
            transport.Responder = (fake, _) => fake.PushClose(code);

            ObsFailure failure = await client.ConnectAsync(ObsEndpoint.Default.Uri, () => "wrong", CancellationToken.None);

            Assert.Equal(expected, failure.ToString());
            Assert.Equal(expected, (await client.Closed).ToString());
        }

        [Fact]
        public async Task RejectsAnUnreadableHandshake()
        {
            transport.Push("garbage");

            Assert.Equal(ObsFailure.ProtocolError,
                await client.ConnectAsync(ObsEndpoint.Default.Uri, () => null, CancellationToken.None));
        }

        [Fact]
        public async Task ReportsAnUnreachableServer()
        {
            transport.ConnectError = new IOException("refused");

            Assert.Equal(ObsFailure.Unreachable,
                await client.ConnectAsync(ObsEndpoint.Default.Uri, () => null, CancellationToken.None));
        }

        [Fact]
        public async Task GivesUpOnASilentServer()
        {
            Task<ObsFailure> connecting = client.ConnectAsync(ObsEndpoint.Default.Uri, () => null, CancellationToken.None);

            delay.Elapse(ObsClient.HandshakeTimeout);

            Assert.Equal(ObsFailure.TimedOut, await connecting);
        }

        [Fact]
        public async Task CancellingStopsTheHandshake()
        {
            using var cancellation = new CancellationTokenSource();
            Task<ObsFailure> connecting = client.ConnectAsync(ObsEndpoint.Default.Uri, () => null, cancellation.Token);

            cancellation.Cancel();

            Assert.Equal(ObsFailure.Cancelled, await connecting);
        }

        [Fact]
        public async Task MatchesResponsesThatArriveOutOfOrder()
        {
            await ConnectAsync();
            Task<ObsResponse> stats = client.RequestAsync(ObsRequestType.GetStats, null, CancellationToken.None);
            Task<ObsResponse> version = client.RequestAsync(ObsRequestType.GetVersion, null, CancellationToken.None);
            IReadOnlyList<JObject> requests = transport.Requests;
            Assert.NotEqual((string)requests[0]["requestId"]!, (string)requests[1]["requestId"]!);

            transport.Push(ObsServerMessages.Response(requests[1], new JObject { ["obsVersion"] = "31.0.0" }));
            transport.Push(ObsServerMessages.Response(requests[0], new JObject { ["availableDiskSpace"] = 10 }));

            Assert.Equal("31.0.0", (string)(await version).Data["obsVersion"]!);
            Assert.Equal(10, (int)(await stats).Data["availableDiskSpace"]!);
        }

        [Fact]
        public async Task ReturnsTheReasonForARejectedRequest()
        {
            await ConnectAsync();
            Task<ObsResponse> pending = client.RequestAsync(ObsRequestType.StartRecord, null, CancellationToken.None);

            transport.Push(ObsServerMessages.Response(transport.Requests[0], code: 500, comment: "Already recording."));
            ObsResponse response = await pending;

            Assert.Equal(ObsOutcome.Rejected, response.Outcome);
            Assert.Equal(500, response.Code);
            Assert.Equal("Already recording.", response.Comment);
        }

        [Fact]
        public async Task TimesOutOneRequestAndIgnoresItsLateResponse()
        {
            await ConnectAsync();
            Task<ObsResponse> pending = client.RequestAsync(ObsRequestType.GetStats, null, CancellationToken.None);

            delay.Elapse(ObsClient.RequestTimeout);
            Assert.Equal(ObsOutcome.TimedOut, (await pending).Outcome);

            transport.Push(ObsServerMessages.Response(transport.Requests[0]));
            transport.Push(ObsServerMessages.Event(ObsEventType.ExitStarted, new JObject()));
            ObsUpdate? update = null;
            await Wait.Until(() => (update = inbox.Take()) != null);
            Assert.Equal(ObsEventType.ExitStarted, update!.Event?.Type);
        }

        [Fact]
        public async Task CancellingARequestKeepsTheConnection()
        {
            await ConnectAsync();
            using var cancellation = new CancellationTokenSource();
            Task<ObsResponse> pending = client.RequestAsync(ObsRequestType.GetStats, null, cancellation.Token);

            cancellation.Cancel();

            Assert.Equal(ObsOutcome.Cancelled, (await pending).Outcome);
            Assert.False(client.Closed.IsCompleted);
            Assert.False(transport.Disposed);
        }

        [Fact]
        public async Task FailsEveryPendingRequestWhenTheConnectionDrops()
        {
            await ConnectAsync();
            Task<ObsResponse> first = client.RequestAsync(ObsRequestType.GetStats, null, CancellationToken.None);
            Task<ObsResponse> second = client.RequestAsync(ObsRequestType.GetVersion, null, CancellationToken.None);

            transport.PushClose(1001);

            Assert.Equal(ObsOutcome.Disconnected, (await first).Outcome);
            Assert.Equal(ObsOutcome.Disconnected, (await second).Outcome);
            Assert.Equal(ObsFailure.ConnectionLost, await client.Closed);
            ObsResponse later = await client.RequestAsync(ObsRequestType.GetStats, null, CancellationToken.None);
            Assert.Equal(ObsOutcome.Disconnected, later.Outcome);
            Assert.Same(ObsUpdate.Reset, inbox.Take());
        }

        [Fact]
        public async Task RefusesRequestsBeforeIdentifying()
        {
            ObsResponse response = await client.RequestAsync(ObsRequestType.StartStream, null, CancellationToken.None);

            Assert.Equal(ObsOutcome.Disconnected, response.Outcome);
            Assert.Empty(transport.Sent);
        }

        [Fact]
        public async Task QueuesEventsInArrivalOrderAndSkipsUnreadableMessages()
        {
            await ConnectAsync();
            transport.Push(ObsServerMessages.Event(ObsEventType.CurrentProgramSceneChanged, new JObject { ["sceneName"] = "One" }));
            transport.Push("garbage");
            transport.Push(ObsServerMessages.Event(ObsEventType.ExitStarted, new JObject()));
            var events = new List<string>();

            await Wait.Until(() =>
            {
                if (inbox.Take() is { Event: { } received }) events.Add(received.Type);
                return events.Count == 2;
            });

            Assert.Equal(new[] { ObsEventType.CurrentProgramSceneChanged, ObsEventType.ExitStarted }, events);
        }

        [Fact]
        public async Task ClosesTheTransportAndDisposesIt()
        {
            await ConnectAsync();

            await client.CloseAsync();

            Assert.True(transport.CloseRequested);
            Assert.True(transport.Disposed);
            Assert.Equal(ObsFailure.Cancelled, await client.Closed);
        }

        [Fact]
        public void TheInboxDropsTheOldestUpdatesWhenFull()
        {
            for (int index = 0; index <= ObsInbox.Capacity; index++)
                inbox.Add(ObsUpdate.From(new ObsEvent(index.ToString(), new JObject())));

            Assert.Equal("1", inbox.Take()!.Event!.Type);
        }

        private async Task ConnectAsync()
        {
            transport.Push(ObsServerMessages.Hello());
            transport.Push(ObsServerMessages.Identified());
            Assert.Equal(ObsFailure.None,
                await client.ConnectAsync(ObsEndpoint.Default.Uri, () => null, CancellationToken.None));
        }
    }
}
