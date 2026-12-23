// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Functions;
using Zetori.History;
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
            var current = SessionStats.Current;
            SessionSeconds = current.Seconds;
            SessionTags = current.Tags;
            SessionTimesTagged = current.Tagged;
            SessionDistanceMetres = current.Distance;
            SessionBestRunSeconds = current.BestRun;
            ProfileAvailable = FunctionLoader.IsLoaded(FunctionId.Profile) && !SessionStats.ProfileUnavailable;
            var lifetime = SessionStats.History.Lifetime.Combine(current);
            LifetimeSeconds = lifetime.Seconds;
            LifetimeTags = lifetime.Tags;
            LifetimeBestRunSeconds = lifetime.BestRun;
            LifetimeDistanceMetres = lifetime.Distance;

            FrameTimeMs = frames.Count > 0 ? frames.MeanMs(0) : null;
            OnePercentLowFps = frames.Count > 0 ? frames.LowFps : null;
            FrameSpikes = frames.Spikes;
            Recording = ReplaySession.IsRecording;
            RecordedSeconds = ReplaySession.RecordedSeconds;
            ReplayCursorSeconds = ReplaySession.Player?.Cursor;
            ReplayPlaying = ReplaySession.Player?.Playing == true;
        }

        public double SessionSeconds { get; }

        public int SessionTags { get; }

        public int SessionTimesTagged { get; }

        public double SessionDistanceMetres { get; }

        public float SessionBestRunSeconds { get; }

        public bool ProfileAvailable { get; }

        public double LifetimeSeconds { get; }

        public int LifetimeTags { get; }

        public float LifetimeBestRunSeconds { get; }

        public double LifetimeDistanceMetres { get; }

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
