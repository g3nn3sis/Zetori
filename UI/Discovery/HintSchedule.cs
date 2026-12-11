// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Discovery
{
    internal sealed class HintSchedule
    {
        private const float StartupQuietSeconds = 45f;
        private const float GapSeconds = 240f;
        private const int MaximumPerLaunch = 3;

        private readonly float?[] holdStarts;
        private float? firstAllowed;
        private float? lastClose;
        private int shownThisLaunch;

        internal bool Showing { get; private set; }

        internal HintSchedule(int count) => holdStarts = new float?[count];

        internal int? Tick(float now, bool allowed, IReadOnlyList<HintState> hints)
        {
            if (allowed && firstAllowed == null) firstAllowed = now;
            int count = Math.Min(hints.Count, holdStarts.Length);
            for (int i = 0; i < count; i++) TrackHold(i, now, allowed, hints[i]);
            if (!allowed || Showing) return null;
            bool paced = Paced(now);
            for (int i = 0; i < count; i++)
            {
                if (holdStarts[i] is not float start || now - start < hints[i].HoldSeconds) continue;
                if (!hints[i].Immediate && !paced) continue;
                Showing = true;
                if (!hints[i].Immediate) shownThisLaunch++;
                return i;
            }
            return null;
        }

        internal void Close(float now)
        {
            Showing = false;
            lastClose = now;
        }

        private void TrackHold(int index, float now, bool allowed, HintState hint)
        {
            if (!allowed || Showing || hint.Seen || !hint.Ready) holdStarts[index] = null;
            else holdStarts[index] ??= now;
        }

        private bool Paced(float now) =>
            firstAllowed is float first && now - first >= StartupQuietSeconds
            && (lastClose is not float closed || now - closed >= GapSeconds)
            && shownThisLaunch < MaximumPerLaunch;
    }
}
