// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Newtonsoft.Json.Linq;

namespace Zetori.Obs
{
    internal sealed partial class ObsSession
    {
        internal const int MinimumTransitionMilliseconds = 50;
        internal const int MaximumTransitionMilliseconds = 20000;

        private static readonly string[] statusRequests =
        {
            ObsRequestType.GetRecordStatus,
            ObsRequestType.GetReplayBufferStatus,
            ObsRequestType.GetStreamStatus,
            ObsRequestType.GetStats,
            ObsRequestType.GetSceneList,
            ObsRequestType.GetSceneTransitionList,
            ObsRequestType.GetCurrentSceneTransition
        };

        internal Task RefreshAsync(CancellationToken cancellation = default) =>
            Task.WhenAll(statusRequests.Select(request => RequestAsync(request, null, cancellation)));

        internal Task<ObsResponse> StartRecordAsync(CancellationToken cancellation = default) =>
            RequestAsync(ObsRequestType.StartRecord, null, cancellation);

        internal Task<ObsResponse> StopRecordAsync(CancellationToken cancellation = default) =>
            RequestAsync(ObsRequestType.StopRecord, null, cancellation);

        internal Task<ObsResponse> PauseRecordAsync(CancellationToken cancellation = default) =>
            RequestAsync(ObsRequestType.PauseRecord, null, cancellation);

        internal Task<ObsResponse> ResumeRecordAsync(CancellationToken cancellation = default) =>
            RequestAsync(ObsRequestType.ResumeRecord, null, cancellation);

        internal Task<ObsResponse> StartReplayBufferAsync(CancellationToken cancellation = default) =>
            RequestAsync(ObsRequestType.StartReplayBuffer, null, cancellation);

        internal Task<ObsResponse> StopReplayBufferAsync(CancellationToken cancellation = default) =>
            RequestAsync(ObsRequestType.StopReplayBuffer, null, cancellation);

        internal Task<ObsResponse> SaveReplayBufferAsync(CancellationToken cancellation = default) =>
            RequestAsync(ObsRequestType.SaveReplayBuffer, null, cancellation);

        internal Task<ObsResponse> StartStreamAsync(CancellationToken cancellation = default) =>
            RequestAsync(ObsRequestType.StartStream, null, cancellation);

        internal Task<ObsResponse> StopStreamAsync(CancellationToken cancellation = default) =>
            RequestAsync(ObsRequestType.StopStream, null, cancellation);

        internal Task<ObsResponse> SetSceneAsync(string sceneName, CancellationToken cancellation = default) =>
            RequestAsync(ObsRequestType.SetCurrentProgramScene, new JObject { ["sceneName"] = sceneName }, cancellation);

        internal Task<ObsResponse> SetTransitionAsync(string transitionName, CancellationToken cancellation = default) =>
            RequestAsync(ObsRequestType.SetCurrentSceneTransition, new JObject { ["transitionName"] = transitionName }, cancellation);

        internal Task<ObsResponse> SetTransitionDurationAsync(int milliseconds, CancellationToken cancellation = default)
        {
            int duration = Math.Max(MinimumTransitionMilliseconds, Math.Min(milliseconds, MaximumTransitionMilliseconds));
            return RequestAsync(ObsRequestType.SetCurrentSceneTransitionDuration,
                new JObject { ["transitionDuration"] = duration }, cancellation);
        }

        internal Task<ObsResponse> PerformAsync(ObsAction action, CancellationToken cancellation = default) => action.Kind switch
        {
            ObsActionKind.StartRecord => StartRecordAsync(cancellation),
            ObsActionKind.StopRecord => StopRecordAsync(cancellation),
            ObsActionKind.SaveReplayBuffer => SaveReplayBufferAsync(cancellation),
            ObsActionKind.SwitchScene => SetSceneAsync(action.Scene ?? string.Empty, cancellation),
            _ => Task.FromResult(new ObsResponse(string.Empty, ObsOutcome.Success))
        };
    }
}
