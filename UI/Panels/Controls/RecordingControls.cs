// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Replay.Timeline;

namespace Zetori.UI.Panels.Controls
{
    internal static class RecordingControls
    {
        internal static void DrawActive(IPanelSurface panel)
        {
            panel.Label($"Recording {ReplayTimeline.Format(ReplaySession.RecordedSeconds)} / {ReplayTimeline.Format(ReplaySession.MaxSeconds)}");
            using (panel.Row())
            {
                panel.Button("Stop Recording", ReplaySession.StopRecording);
                panel.Hint("Stop recording and save the replay.");
                DrawMarker(panel);
            }
        }

        internal static void DrawStart(IPanelSurface panel)
        {
            panel.Button("Record", ReplaySession.StartRecording, !ReplaySession.IsReplaying && !ReplaySession.IsLoading);
            panel.Hint("Record the match into a replay until you stop it.");
        }

        internal static void DrawMarker(IPanelSurface panel)
        {
            panel.Button("Add Marker", ReplaySession.AddMarker, ReplaySession.IsCapturing);
            panel.Hint(CasterConfig.MarkerKey);
        }
    }
}
