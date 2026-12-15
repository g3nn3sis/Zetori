// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Onboarding
{
    internal sealed class HintSchedule
    {
        private readonly float startupQuietSeconds;
        private readonly float gapSeconds;
        private readonly int maximumPerLaunch;
        private readonly float?[] holdStarts;
        private float? firstAllowed;
        private float? lastClose;
        private int shownThisLaunch;

        public bool Showing { get; private set; }

        public HintSchedule(int count, float startupQuietSeconds = 45f, float gapSeconds = 240f, int maximumPerLaunch = 3)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (!(startupQuietSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(startupQuietSeconds));
            if (!(gapSeconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(gapSeconds));
            if (maximumPerLaunch < 0) throw new ArgumentOutOfRangeException(nameof(maximumPerLaunch));
            holdStarts = new float?[count];
            this.startupQuietSeconds = startupQuietSeconds;
            this.gapSeconds = gapSeconds;
            this.maximumPerLaunch = maximumPerLaunch;
        }

        public int? Tick(float now, bool allowed, IReadOnlyList<HintState> hints)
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

        public void Close(float now)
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
            firstAllowed is float first && now - first >= startupQuietSeconds
            && (lastClose is not float closed || now - closed >= gapSeconds)
            && shownThisLaunch < maximumPerLaunch;
    }
}
