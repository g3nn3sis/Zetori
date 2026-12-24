// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Newtonsoft.Json.Linq;
using Xunit;
using Zetori.Obs;

namespace Zetori.Tests.Obs
{
    public sealed class ObsSessionTests : IDisposable
    {
        private const string Password = "correct horse battery staple";

        private readonly ManualDelay delay = new ManualDelay();
        private readonly List<FakeObsTransport> transports = new List<FakeObsTransport>();
        private readonly List<ObsSession> sessions = new List<ObsSession>();

        public void Dispose()
        {
            foreach (ObsSession session in sessions) session.Dispose();
        }

        [Fact]
        public void RefusesARemoteHostThatWasNotAllowed()
        {
            ObsSession session = Create(_ => Accepting(), ObsEndpoint.Parse("192.168.1.20:4455")!);

            session.Start();

            Assert.Equal(ObsConnectionState.Failed, session.State);
            Assert.Equal(ObsSession.RemoteRefusedError, session.LastError);
            Assert.Empty(transports);
        }

        [Fact]
        public async Task ConnectsToARemoteHostOnceAllowed()
        {
            ObsSession session = Create(_ => Accepting(), ObsEndpoint.Parse("192.168.1.20:4455")!, remoteAllowed: true);

            session.Start();

            await Wait.Until(() => session.State == ObsConnectionState.Connected);
            Assert.Equal("192.168.1.20", Transport(0).ConnectedTo!.Host);
            Assert.Null(session.LastError);
        }

        [Theory]
        [InlineData(4009)]
        [InlineData(4010)]
        [InlineData(4011)]
        public async Task DoesNotRetryAfterAFinalRefusal(int code)
        {
            ObsSession session = Create(_ => Closing(code));

            session.Start();

            await Wait.Until(() => session.State == ObsConnectionState.Failed);
            Assert.Single(transports);
            Assert.NotNull(session.LastError);
            Assert.DoesNotContain(Password, session.LastError);
            Assert.False(delay.IsWaiting(TimeSpan.FromSeconds(1)));
        }

        [Fact]
        public async Task StaysAwayAfterObsKicksALiveConnection()
        {
            ObsSession session = Create(_ => Accepting());
            session.Start();
            await Wait.Until(() => session.State == ObsConnectionState.Connected);

            Transport(0).PushClose(4011);

            await Wait.Until(() => session.State == ObsConnectionState.Failed);
            Assert.Single(transports);
            Assert.False(delay.IsWaiting(TimeSpan.FromSeconds(1)));
        }

        [Fact]
        public async Task KeepsThePasswordOutOfConnectionErrors()
        {
            ObsSession session = Create(_ => new FakeObsTransport { ConnectError = new IOException($"failed for {Password}") });

            session.Start();

            await Wait.Until(() => session.State == ObsConnectionState.Reconnecting);
            Assert.NotNull(session.LastError);
            Assert.DoesNotContain(Password, session.LastError);
        }

        [Fact]
        public async Task BacksOffBetweenAttemptsAndStartsOverAfterSuccess()
        {
            ObsSession session = Create(attempt => attempt == 3 ? Accepting() : Unreachable());

            session.Start();
            foreach (int seconds in new[] { 1, 2, 4 }) await ElapseAsync(TimeSpan.FromSeconds(seconds));
            await Wait.Until(() => session.State == ObsConnectionState.Connected);
            Assert.Null(session.LastError);

            Transport(3).PushClose(1001);

            await Wait.Until(() => delay.IsWaiting(TimeSpan.FromSeconds(1)));
            Assert.Equal(ObsConnectionState.Reconnecting, session.State);
            await Wait.Until(() => Transport(3).Disposed);
        }

        [Fact]
        public async Task StaysFailedWithoutAutomaticReconnect()
        {
            ObsSession session = Create(_ => Unreachable(), autoReconnect: false);

            session.Start();

            await Wait.Until(() => session.State == ObsConnectionState.Failed);
            Assert.Single(transports);
        }

        [Fact]
        public async Task RetryTriesAgainAfterAFailure()
        {
            ObsSession session = Create(attempt => attempt == 0 ? Closing(4009) : Accepting());
            session.Start();
            await Wait.Until(() => session.State == ObsConnectionState.Failed);

            session.Retry();

            await Wait.Until(() => session.State == ObsConnectionState.Connected);
            Assert.Equal(2, transports.Count);
        }

        [Fact]
        public async Task StopCancelsAPendingReconnect()
        {
            ObsSession session = Create(_ => Unreachable());
            session.Start();
            await Wait.Until(() => delay.IsWaiting(TimeSpan.FromSeconds(1)));

            session.Stop();

            Assert.Equal(ObsConnectionState.Stopped, session.State);
            Assert.Null(session.LastError);
            await Wait.Until(() => !delay.IsWaiting(TimeSpan.FromSeconds(1)));
            Assert.Single(transports);
        }

        [Fact]
        public async Task StopClosesTheConnectionAndClearsStatus()
        {
            ObsSession session = Create(_ => Accepting());
            session.Start();
            await Wait.Until(() => session.State == ObsConnectionState.Connected);
            await session.RefreshAsync();
            Assert.Null(session.DequeueEvent());
            Assert.True(session.Status.Recording);

            session.Stop();

            Assert.Null(session.DequeueEvent());
            Assert.False(session.Status.Recording);
            await Wait.Until(() => Transport(0).Disposed);
            Assert.True(Transport(0).CloseRequested);
            Assert.Equal(ObsOutcome.Disconnected, (await session.StartRecordAsync()).Outcome);
        }

        [Fact]
        public async Task DisposedSessionsDoNotStartAgain()
        {
            ObsSession session = Create(_ => Accepting());
            session.Start();
            await Wait.Until(() => session.State == ObsConnectionState.Connected);

            session.Dispose();
            session.Start();
            session.Retry();

            Assert.Equal(ObsConnectionState.Stopped, session.State);
            Assert.Single(transports);
        }

        [Fact]
        public async Task RefreshFillsTheStatus()
        {
            ObsSession session = Create(_ => Accepting());
            session.Start();
            await Wait.Until(() => session.State == ObsConnectionState.Connected);

            await session.RefreshAsync();
            Assert.Null(session.DequeueEvent());

            Assert.Equal(7, Transport(0).Requests.Count);
            ObsStatus status = session.Status;
            Assert.True(status.Recording);
            Assert.Equal(TimeSpan.FromSeconds(90), status.RecordDuration);
            Assert.True(status.ReplayBufferActive);
            Assert.True(status.Streaming);
            Assert.Equal(12, status.StreamSkippedFrames);
            Assert.Equal(2048.5, status.AvailableDiskSpaceMegabytes);
            Assert.Equal("Game", status.CurrentScene);
            Assert.Equal(new[] { "Game", "Intermission" }, status.Scenes);
            Assert.Equal(new[] { "Cut", "Fade" }, status.Transitions);
            Assert.Equal("Fade", status.CurrentTransition);
            Assert.Equal(300, status.TransitionDurationMilliseconds);
            Assert.False(status.TransitionFixed);
        }

        [Fact]
        public async Task HandsEventsToTheCallerAndAppliesThem()
        {
            ObsSession session = Create(_ => Accepting());
            session.Start();
            await Wait.Until(() => session.State == ObsConnectionState.Connected);
            Transport(0).Push(ObsServerMessages.Event(ObsEventType.ReplayBufferSaved,
                new JObject { ["savedReplayPath"] = "D:/clips/replay.mkv" }));
            ObsEvent? received = null;

            await Wait.Until(() => (received = session.DequeueEvent()) != null);

            Assert.Equal(ObsEventType.ReplayBufferSaved, received!.Type);
            Assert.Equal("D:/clips/replay.mkv", session.Status.LastSavedReplayPath);
        }

        [Fact]
        public async Task CommandsSendTheExpectedRequests()
        {
            ObsSession session = Create(_ => Accepting());
            session.Start();
            await Wait.Until(() => session.State == ObsConnectionState.Connected);

            Assert.True((await session.PerformAsync(ObsAction.SwitchScene("Intermission"))).Succeeded);
            Assert.True((await session.PerformAsync(ObsAction.SaveReplayBuffer)).Succeeded);
            Assert.True((await session.SetTransitionDurationAsync(5)).Succeeded);
            Assert.True((await session.SetTransitionDurationAsync(90000)).Succeeded);
            Assert.True((await session.PerformAsync(ObsAction.None)).Succeeded);

            IReadOnlyList<JObject> requests = Transport(0).Requests;
            Assert.Equal(new[]
            {
                "SetCurrentProgramScene", "SaveReplayBuffer",
                "SetCurrentSceneTransitionDuration", "SetCurrentSceneTransitionDuration"
            }, requests.Select(request => (string)request["requestType"]!));
            Assert.Equal("Intermission", (string)requests[0]["requestData"]!["sceneName"]!);
            Assert.Equal(50, (int)requests[2]["requestData"]!["transitionDuration"]!);
            Assert.Equal(20000, (int)requests[3]["requestData"]!["transitionDuration"]!);
        }

        private ObsSession Create(Func<int, FakeObsTransport> next, ObsEndpoint? endpoint = null, bool autoReconnect = true,
            bool remoteAllowed = false)
        {
            var session = new ObsSession(endpoint ?? ObsEndpoint.Default, () => Password, autoReconnect, remoteAllowed, () =>
            {
                lock (transports)
                {
                    FakeObsTransport transport = next(transports.Count);
                    transports.Add(transport);
                    return transport;
                }
            }, delay.Delay);
            sessions.Add(session);
            return session;
        }

        private FakeObsTransport Transport(int index)
        {
            lock (transports) return transports[index];
        }

        private async Task ElapseAsync(TimeSpan duration)
        {
            await Wait.Until(() => delay.IsWaiting(duration));
            delay.Elapse(duration);
        }

        private static FakeObsTransport Unreachable() => new FakeObsTransport { ConnectError = new IOException("refused") };

        private static FakeObsTransport Closing(int code)
        {
            var transport = new FakeObsTransport { Responder = (fake, _) => fake.PushClose(code, Password) };
            transport.Push(ObsServerMessages.Hello(true));
            return transport;
        }

        private static FakeObsTransport Accepting()
        {
            var transport = new FakeObsTransport
            {
                Responder = (fake, message) => fake.Push((int)message["op"]! == 1
                    ? ObsServerMessages.Identified()
                    : ObsServerMessages.Response((JObject)message["d"]!, Answer((string)message["d"]!["requestType"]!)))
            };
            transport.Push(ObsServerMessages.Hello(true));
            return transport;
        }

        private static JObject? Answer(string requestType) => requestType switch
        {
            "GetRecordStatus" => JObject.Parse("{\"outputActive\":true,\"outputPaused\":false,\"outputDuration\":90000}"),
            "GetReplayBufferStatus" => JObject.Parse("{\"outputActive\":true}"),
            "GetStreamStatus" => JObject.Parse("{\"outputActive\":true,\"outputSkippedFrames\":12,\"outputTotalFrames\":600}"),
            "GetStats" => JObject.Parse("{\"availableDiskSpace\":2048.5}"),
            "GetSceneList" => JObject.Parse("{\"currentProgramSceneName\":\"Game\",\"scenes\":[" +
                "{\"sceneName\":\"Intermission\",\"sceneIndex\":0},{\"sceneName\":\"Game\",\"sceneIndex\":1}]}"),
            "GetSceneTransitionList" => JObject.Parse("{\"currentSceneTransitionName\":\"Fade\"," +
                "\"transitions\":[{\"transitionName\":\"Cut\"},{\"transitionName\":\"Fade\"}]}"),
            "GetCurrentSceneTransition" => JObject.Parse(
                "{\"transitionName\":\"Fade\",\"transitionDuration\":300,\"transitionFixed\":false}"),
            _ => null
        };
    }
}
