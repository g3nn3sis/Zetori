// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Obs
{
    internal sealed class ObsStatus
    {
        internal bool Recording { get; set; }

        internal bool RecordingPaused { get; set; }

        internal TimeSpan RecordDuration { get; set; }

        internal long RecordBytes { get; set; }

        internal bool ReplayBufferActive { get; set; }

        internal string? LastSavedReplayPath { get; set; }

        internal bool Streaming { get; set; }

        internal bool StreamReconnecting { get; set; }

        internal TimeSpan StreamDuration { get; set; }

        internal double StreamCongestion { get; set; }

        internal long StreamBytes { get; set; }

        internal long StreamSkippedFrames { get; set; }

        internal long StreamTotalFrames { get; set; }

        internal double? AvailableDiskSpaceMegabytes { get; set; }

        internal long RenderSkippedFrames { get; set; }

        internal long RenderTotalFrames { get; set; }

        internal long OutputSkippedFrames { get; set; }

        internal long OutputTotalFrames { get; set; }

        internal string? CurrentScene { get; set; }

        internal IReadOnlyList<string> Scenes { get; set; } = Array.Empty<string>();

        internal string? CurrentTransition { get; set; }

        internal IReadOnlyList<string> Transitions { get; set; } = Array.Empty<string>();

        internal int? TransitionDurationMilliseconds { get; set; }

        internal bool TransitionFixed { get; set; }

        internal void Reset()
        {
            Recording = false;
            RecordingPaused = false;
            RecordDuration = TimeSpan.Zero;
            RecordBytes = 0;
            ReplayBufferActive = false;
            Streaming = false;
            StreamReconnecting = false;
            StreamDuration = TimeSpan.Zero;
            StreamCongestion = 0;
            StreamBytes = 0;
            StreamSkippedFrames = 0;
            StreamTotalFrames = 0;
            AvailableDiskSpaceMegabytes = null;
            RenderSkippedFrames = 0;
            RenderTotalFrames = 0;
            OutputSkippedFrames = 0;
            OutputTotalFrames = 0;
            CurrentScene = null;
            Scenes = Array.Empty<string>();
            CurrentTransition = null;
            Transitions = Array.Empty<string>();
            TransitionDurationMilliseconds = null;
            TransitionFixed = false;
        }
    }
}
