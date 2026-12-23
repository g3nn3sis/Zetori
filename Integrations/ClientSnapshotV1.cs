// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Player.Performance;
using Zetori.Replay;

namespace Zetori.Integrations
{
    public readonly struct ClientSnapshotV1
    {
        public static bool TryRead(out ClientSnapshotV1 snapshot)
        {
            if (!ComponentHost.IsRunning)
            {
                snapshot = default;
                return false;
            }

            snapshot = new ClientSnapshotV1(FrameMonitor.History);
            return true;
        }

        private ClientSnapshotV1(FrameHistory frames)
        {
            FrameTimeMs = frames.Count > 0 ? frames.MeanMs(0) : null;
            OnePercentLowFps = frames.Count > 0 ? frames.LowFps : null;
            FrameSpikes = frames.Spikes;
            Recording = ReplaySession.IsRecording;
            RecordedSeconds = ReplaySession.RecordedSeconds;
            ReplayCursorSeconds = ReplaySession.Player?.Cursor;
            ReplayPlaying = ReplaySession.Player?.Playing == true;
        }

        public double SessionSeconds => 0;

        public int SessionTags => 0;

        public int SessionTimesTagged => 0;

        public double SessionDistanceMetres => 0;

        public float SessionBestRunSeconds => 0f;

        public bool ProfileAvailable => false;

        public double LifetimeSeconds => 0;

        public int LifetimeTags => 0;

        public float LifetimeBestRunSeconds => 0f;

        public double LifetimeDistanceMetres => 0;

        public float? FrameTimeMs { get; }

        public float? OnePercentLowFps { get; }

        public int FrameSpikes { get; }

        public bool TrainingActive => false;

        public bool RouteRunning => false;

        public float? RouteElapsedSeconds => null;

        public float? RouteBestSeconds => null;

        public bool Recording { get; }

        public float RecordedSeconds { get; }

        public float? ReplayCursorSeconds { get; }

        public bool ReplayPlaying { get; }
    }
}
