// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Cheats.Signals
{
    internal sealed class SignalRecord
    {
        internal const float FarTagDistance = 1.5f;
        private const int FarTagsToFlag = 2;
        private const int MaximumReasons = 8;
        private const float TakeoverFadeSeconds = 600f;
        private const float TakeoversToFlag = 1f;
        private const float TamperFadeSeconds = 120f;
        private const float TamperingToFlag = 2f;

        private readonly List<string> reasons = new List<string>();
        private SignalKind announced;

        internal SignalRecord(float now) => Created = now;

        internal float Created { get; }
        internal float Watched { get; private set; }
        internal int Tags { get; private set; }
        internal int FarTags { get; private set; }
        internal float LongestTag { get; private set; }
        internal string[] ModKeys { get; private set; } = Array.Empty<string>();
        internal SystemProperties QuestOverrides { get; private set; }
        internal MessageRate Messages { get; } = new MessageRate();
        internal TalliedSignal MasterTakeovers { get; } = new TalliedSignal(TakeoverFadeSeconds, TakeoversToFlag);
        internal TalliedSignal Tampering { get; } = new TalliedSignal(TamperFadeSeconds, TamperingToFlag);
        internal SyncTiming Timing { get; } = new SyncTiming();
        internal RawStatsWatch StatsWatch { get; } = new RawStatsWatch();

        internal bool FarTagging => FarTags >= FarTagsToFlag;
        internal bool Spamming => Messages.Spamming;
        internal bool TookMaster => MasterTakeovers.Raised;
        internal bool Tampered => Tampering.Raised;
        internal bool LagTricks => Timing.Tricking;
        internal bool Modded => ModKeys.Length > 0;
        internal bool Tweaked => QuestOverrides != 0;
        internal bool Reported => reasons.Count > 0;
        internal IReadOnlyList<string> ReportReasons => reasons;

        internal SignalKind Raised =>
            Kind(Reported, SignalKind.GameReport) | Kind(Modded, SignalKind.ModData) | Kind(Tweaked, SignalKind.QuestTweaks)
            | Kind(FarTagging, SignalKind.TagReach) | Kind(Spamming, SignalKind.NetworkSpam)
            | Kind(TookMaster, SignalKind.MasterTheft) | Kind(Tampered, SignalKind.PropertyTampering) | Kind(LagTricks, SignalKind.Timing);

        internal int Count => CountOf(Raised);

        internal void Watch(float deltaTime) => Watched += deltaTime;

        internal void ObserveTraffic(int rate, float spamRate) => Messages.Observe(rate, spamRate);

        internal void ObserveTag(float distance)
        {
            Tags++;
            LongestTag = Mathf.Max(LongestTag, distance);
            if (distance >= FarTagDistance) FarTags++;
        }

        internal void ObserveProfile(string[] modKeys, SystemProperties questOverrides)
        {
            ModKeys = modKeys;
            QuestOverrides = questOverrides;
        }

        internal void ObserveReport(string reason)
        {
            if (reasons.Count < MaximumReasons && !reasons.Contains(reason)) reasons.Add(reason);
        }

        internal SignalKind TakeNewlyRaised(SignalKind mask)
        {
            SignalKind current = Raised;
            announced &= current;
            SignalKind raised = current & mask & ~announced;
            announced |= raised;
            return raised;
        }

        private static SignalKind Kind(bool raised, SignalKind kind) => raised ? kind : SignalKind.None;

        private static int CountOf(SignalKind kinds)
        {
            int count = 0;
            for (int bits = (int)kinds; bits != 0; bits &= bits - 1) count++;
            return count;
        }
    }
}
