// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Newtonsoft.Json.Linq;
using Xunit;
using Zetori.Obs;

namespace Zetori.Tests.Obs
{
    public sealed class ObsStatusReaderTests
    {
        private readonly ObsStatus status = new ObsStatus();

        [Fact]
        public void FollowsRecordStateEvents()
        {
            Record("STARTING", false);
            Assert.False(status.Recording);

            Record("STARTED", true);
            Assert.True(status.Recording);

            Record("PAUSED", false);
            Assert.True(status.Recording);
            Assert.True(status.RecordingPaused);

            Record("RESUMED", true);
            Assert.False(status.RecordingPaused);

            Record("STOPPING", false);
            Assert.True(status.Recording);

            Record("STOPPED", false);
            Assert.False(status.Recording);
        }

        [Fact]
        public void FollowsStreamAndReplayBufferEvents()
        {
            Output(ObsEventType.StreamStateChanged, "STARTED", true);
            Output(ObsEventType.StreamStateChanged, "RECONNECTING", false);
            Assert.True(status.Streaming);
            Assert.True(status.StreamReconnecting);

            Output(ObsEventType.StreamStateChanged, "RECONNECTED", true);
            Assert.False(status.StreamReconnecting);

            Output(ObsEventType.StreamStateChanged, "STOPPED", false);
            Assert.False(status.Streaming);

            Output(ObsEventType.ReplayBufferStateChanged, "STARTED", true);
            Assert.True(status.ReplayBufferActive);
            Output(ObsEventType.ReplayBufferStateChanged, "STOPPED", false);
            Assert.False(status.ReplayBufferActive);
        }

        [Fact]
        public void FollowsSceneAndTransitionEvents()
        {
            Apply(ObsEventType.CurrentProgramSceneChanged, "{\"sceneName\":\"Lobby\"}");
            Apply(ObsEventType.SceneListChanged,
                "{\"scenes\":[{\"sceneName\":\"Lobby\",\"sceneIndex\":0},{\"sceneName\":\"Match\",\"sceneIndex\":1},5]}");
            Apply(ObsEventType.CurrentSceneTransitionChanged, "{\"transitionName\":\"Swipe\"}");
            Apply(ObsEventType.CurrentSceneTransitionDurationChanged, "{\"transitionDuration\":750}");

            Assert.Equal("Lobby", status.CurrentScene);
            Assert.Equal(new[] { "Match", "Lobby" }, status.Scenes);
            Assert.Equal("Swipe", status.CurrentTransition);
            Assert.Equal(750, status.TransitionDurationMilliseconds);
        }

        [Fact]
        public void AcceptsATransitionWithoutADuration()
        {
            Respond(ObsRequestType.GetCurrentSceneTransition, ObsOutcome.Success,
                "{\"transitionName\":\"Cut\",\"transitionDuration\":null,\"transitionFixed\":true}");

            Assert.Null(status.TransitionDurationMilliseconds);
            Assert.True(status.TransitionFixed);
        }

        [Fact]
        public void IgnoresRejectedResponsesAndUnusableNumbers()
        {
            status.ReplayBufferActive = true;

            Respond(ObsRequestType.GetReplayBufferStatus, ObsOutcome.Rejected, "{}");
            Respond(ObsRequestType.GetRecordStatus, ObsOutcome.Success,
                "{\"outputActive\":true,\"outputDuration\":1e300,\"outputBytes\":\"many\"}");

            Assert.True(status.ReplayBufferActive);
            Assert.Equal(TimeSpan.Zero, status.RecordDuration);
            Assert.Equal(0, status.RecordBytes);
        }

        [Fact]
        public void ADisconnectClearsLiveStateButRemembersTheLastReplay()
        {
            Apply(ObsEventType.ReplayBufferSaved, "{\"savedReplayPath\":\"D:/replay.mkv\"}");
            Record("STARTED", true);

            ObsStatusReader.Apply(status, ObsUpdate.Reset);

            Assert.False(status.Recording);
            Assert.Equal("D:/replay.mkv", status.LastSavedReplayPath);
        }

        private void Record(string state, bool active) => Output(ObsEventType.RecordStateChanged, state, active);

        private void Output(string type, string state, bool active) => Apply(type,
            new JObject { ["outputActive"] = active, ["outputState"] = "OBS_WEBSOCKET_OUTPUT_" + state }.ToString());

        private void Apply(string type, string data) =>
            ObsStatusReader.Apply(status, ObsUpdate.From(new ObsEvent(type, JObject.Parse(data))));

        private void Respond(string requestType, ObsOutcome outcome, string data) =>
            ObsStatusReader.Apply(status, ObsUpdate.From(new ObsResponse(requestType, outcome, data: JObject.Parse(data))));
    }
}
