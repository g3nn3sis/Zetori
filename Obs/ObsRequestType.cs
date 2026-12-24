// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Obs
{
    internal static class ObsRequestType
    {
        internal const string GetVersion = "GetVersion";
        internal const string GetStats = "GetStats";
        internal const string GetRecordStatus = "GetRecordStatus";
        internal const string StartRecord = "StartRecord";
        internal const string StopRecord = "StopRecord";
        internal const string PauseRecord = "PauseRecord";
        internal const string ResumeRecord = "ResumeRecord";
        internal const string GetRecordDirectory = "GetRecordDirectory";
        internal const string GetReplayBufferStatus = "GetReplayBufferStatus";
        internal const string StartReplayBuffer = "StartReplayBuffer";
        internal const string StopReplayBuffer = "StopReplayBuffer";
        internal const string SaveReplayBuffer = "SaveReplayBuffer";
        internal const string GetStreamStatus = "GetStreamStatus";
        internal const string StartStream = "StartStream";
        internal const string StopStream = "StopStream";
        internal const string GetSceneList = "GetSceneList";
        internal const string SetCurrentProgramScene = "SetCurrentProgramScene";
        internal const string GetSceneTransitionList = "GetSceneTransitionList";
        internal const string GetCurrentSceneTransition = "GetCurrentSceneTransition";
        internal const string SetCurrentSceneTransition = "SetCurrentSceneTransition";
        internal const string SetCurrentSceneTransitionDuration = "SetCurrentSceneTransitionDuration";
    }
}
