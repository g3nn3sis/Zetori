// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Obs
{
    internal static class ObsEventType
    {
        internal const string RecordStateChanged = "RecordStateChanged";
        internal const string ReplayBufferStateChanged = "ReplayBufferStateChanged";
        internal const string ReplayBufferSaved = "ReplayBufferSaved";
        internal const string StreamStateChanged = "StreamStateChanged";
        internal const string CurrentProgramSceneChanged = "CurrentProgramSceneChanged";
        internal const string SceneListChanged = "SceneListChanged";
        internal const string CurrentSceneTransitionChanged = "CurrentSceneTransitionChanged";
        internal const string CurrentSceneTransitionDurationChanged = "CurrentSceneTransitionDurationChanged";
        internal const string ExitStarted = "ExitStarted";
    }
}
