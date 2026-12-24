// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Newtonsoft.Json.Linq;

namespace Zetori.Obs
{
    internal static class ObsStatusReader
    {
        private const string OutputStarted = "OBS_WEBSOCKET_OUTPUT_STARTED";
        private const string OutputStopped = "OBS_WEBSOCKET_OUTPUT_STOPPED";
        private const string OutputPaused = "OBS_WEBSOCKET_OUTPUT_PAUSED";
        private const string OutputResumed = "OBS_WEBSOCKET_OUTPUT_RESUMED";
        private const string OutputReconnecting = "OBS_WEBSOCKET_OUTPUT_RECONNECTING";
        private const string OutputReconnected = "OBS_WEBSOCKET_OUTPUT_RECONNECTED";
        private const long MaximumDurationMilliseconds = 1000L * 60 * 60 * 24 * 365;

        internal static void Apply(ObsStatus status, ObsUpdate update)
        {
            if (update.Event != null) Apply(status, update.Event);
            else if (update.Response == null) status.Reset();
            else if (update.Response.Succeeded) Apply(status, update.Response);
        }

        private static void Apply(ObsStatus status, ObsResponse response)
        {
            JObject data = response.Data;
            switch (response.RequestType)
            {
                case ObsRequestType.GetRecordStatus:
                    ReadRecord(status, data);
                    break;
                case ObsRequestType.GetReplayBufferStatus:
                    status.ReplayBufferActive = ObsJson.Flag(data, "outputActive");
                    break;
                case ObsRequestType.GetStreamStatus:
                    ReadStream(status, data);
                    break;
                case ObsRequestType.GetStats:
                    ReadStats(status, data);
                    break;
                case ObsRequestType.GetSceneList:
                    status.CurrentScene = ObsJson.Text(data, "currentProgramSceneName");
                    status.Scenes = SceneNames(data);
                    break;
                case ObsRequestType.GetSceneTransitionList:
                    status.CurrentTransition = ObsJson.Text(data, "currentSceneTransitionName");
                    status.Transitions = TransitionNames(data);
                    break;
                case ObsRequestType.GetCurrentSceneTransition:
                    status.CurrentTransition = ObsJson.Text(data, "transitionName");
                    status.TransitionDurationMilliseconds = TransitionDuration(data);
                    status.TransitionFixed = ObsJson.Flag(data, "transitionFixed");
                    break;
            }
        }

        private static void Apply(ObsStatus status, ObsEvent obsEvent)
        {
            JObject data = obsEvent.Data;
            switch (obsEvent.Type)
            {
                case ObsEventType.RecordStateChanged:
                    ChangeRecordState(status, ObsJson.Text(data, "outputState"));
                    break;
                case ObsEventType.ReplayBufferStateChanged:
                    ChangeReplayBufferState(status, ObsJson.Text(data, "outputState"));
                    break;
                case ObsEventType.ReplayBufferSaved:
                    status.LastSavedReplayPath = ObsJson.Text(data, "savedReplayPath") ?? status.LastSavedReplayPath;
                    break;
                case ObsEventType.StreamStateChanged:
                    ChangeStreamState(status, ObsJson.Text(data, "outputState"));
                    break;
                case ObsEventType.CurrentProgramSceneChanged:
                    status.CurrentScene = ObsJson.Text(data, "sceneName");
                    break;
                case ObsEventType.SceneListChanged:
                    status.Scenes = SceneNames(data);
                    break;
                case ObsEventType.CurrentSceneTransitionChanged:
                    status.CurrentTransition = ObsJson.Text(data, "transitionName");
                    break;
                case ObsEventType.CurrentSceneTransitionDurationChanged:
                    status.TransitionDurationMilliseconds = TransitionDuration(data);
                    break;
            }
        }

        private static void ReadRecord(ObsStatus status, JObject data)
        {
            status.Recording = ObsJson.Flag(data, "outputActive");
            status.RecordingPaused = ObsJson.Flag(data, "outputPaused");
            status.RecordDuration = Duration(data, "outputDuration");
            status.RecordBytes = ObsJson.Integer(data, "outputBytes");
        }

        private static void ReadStream(ObsStatus status, JObject data)
        {
            status.Streaming = ObsJson.Flag(data, "outputActive");
            status.StreamReconnecting = ObsJson.Flag(data, "outputReconnecting");
            status.StreamDuration = Duration(data, "outputDuration");
            status.StreamCongestion = ObsJson.Number(data, "outputCongestion") ?? 0;
            status.StreamBytes = ObsJson.Integer(data, "outputBytes");
            status.StreamSkippedFrames = ObsJson.Integer(data, "outputSkippedFrames");
            status.StreamTotalFrames = ObsJson.Integer(data, "outputTotalFrames");
        }

        private static void ReadStats(ObsStatus status, JObject data)
        {
            status.AvailableDiskSpaceMegabytes = ObsJson.Number(data, "availableDiskSpace");
            status.RenderSkippedFrames = ObsJson.Integer(data, "renderSkippedFrames");
            status.RenderTotalFrames = ObsJson.Integer(data, "renderTotalFrames");
            status.OutputSkippedFrames = ObsJson.Integer(data, "outputSkippedFrames");
            status.OutputTotalFrames = ObsJson.Integer(data, "outputTotalFrames");
        }

        private static void ChangeRecordState(ObsStatus status, string? state)
        {
            switch (state)
            {
                case OutputStarted:
                case OutputResumed:
                    status.Recording = true;
                    status.RecordingPaused = false;
                    break;
                case OutputPaused:
                    status.Recording = true;
                    status.RecordingPaused = true;
                    break;
                case OutputStopped:
                    status.Recording = false;
                    status.RecordingPaused = false;
                    status.RecordDuration = TimeSpan.Zero;
                    status.RecordBytes = 0;
                    break;
            }
        }

        private static void ChangeReplayBufferState(ObsStatus status, string? state)
        {
            if (state == OutputStarted) status.ReplayBufferActive = true;
            else if (state == OutputStopped) status.ReplayBufferActive = false;
        }

        private static void ChangeStreamState(ObsStatus status, string? state)
        {
            switch (state)
            {
                case OutputStarted:
                case OutputReconnected:
                    status.Streaming = true;
                    status.StreamReconnecting = false;
                    break;
                case OutputReconnecting:
                    status.Streaming = true;
                    status.StreamReconnecting = true;
                    break;
                case OutputStopped:
                    status.Streaming = false;
                    status.StreamReconnecting = false;
                    status.StreamDuration = TimeSpan.Zero;
                    break;
            }
        }

        private static TimeSpan Duration(JObject data, string name) =>
            TimeSpan.FromMilliseconds(Math.Max(0, Math.Min(ObsJson.Integer(data, name), MaximumDurationMilliseconds)));

        private static int? TransitionDuration(JObject data) =>
            ObsJson.Number(data, "transitionDuration") is { } milliseconds
                ? (int)Math.Max(0, Math.Min(milliseconds, int.MaxValue))
                : null;

        private static string[] SceneNames(JObject data) => Items(data, "scenes")
            .OrderByDescending(scene => ObsJson.Integer(scene, "sceneIndex"))
            .Select(scene => ObsJson.Text(scene, "sceneName"))
            .OfType<string>()
            .ToArray();

        private static string[] TransitionNames(JObject data) => Items(data, "transitions")
            .Select(transition => ObsJson.Text(transition, "transitionName"))
            .OfType<string>()
            .ToArray();

        private static IEnumerable<JObject> Items(JObject data, string name) =>
            (data[name] as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>();
    }
}
