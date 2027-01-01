// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Replay.Timeline;
using Zetori.UI.Sounds;

namespace Zetori.UI.Sections.Controls
{
    internal static class RecordingControls
    {
        internal static void DrawActive(IControlSurface surface)
        {
            surface.Label($"Recording {ReplayTimeline.Format(ReplaySession.RecordedSeconds)} / {ReplayTimeline.Format(ReplaySession.MaxSeconds)}");
            using (surface.Row())
            {
                surface.Button("Stop Recording", ReplaySession.StopRecording);
                surface.Hint("Stop recording and save the replay.");
                DrawMarker(surface);
            }
        }

        internal static void DrawStart(IControlSurface surface)
        {
            surface.Button("Record", StartRecording, !ReplaySession.IsReplaying && !ReplaySession.IsLoading);
            surface.Hint("Record the match into a replay until you stop it.");
        }

        internal static void StartRecording()
        {
            if (ReplaySession.IsRecording) return;
            ReplaySession.StartRecording();
            if (ReplaySession.IsRecording) InteractionSounds.Play(InteractionCue.Confirm);
        }

        internal static void Toggle()
        {
            if (ReplaySession.IsRecording) ReplaySession.StopRecording();
            else if (!ReplaySession.IsReplaying && !ReplaySession.IsLoading) StartRecording();
        }

        internal static void DrawMarker(IControlSurface surface)
        {
            surface.Button("Add Marker", ReplaySession.AddMarker);
            surface.Hint(CasterConfig.MarkerKey);
        }
    }
}
