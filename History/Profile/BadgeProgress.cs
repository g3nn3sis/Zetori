// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.History.Profile
{
    internal readonly struct BadgeProgress
    {
        internal string Title { get; }
        internal double Value { get; }
        internal int Target { get; }
        internal string Earned { get; }
        internal float Fraction => (float)Math.Min(1, Value / Target);

        private BadgeProgress(string title, double value, int bronze, int silver, int gold)
        {
            Title = title;
            Value = value;
            Target = value < bronze ? bronze : value < silver ? silver : gold;
            Earned = value >= gold ? "Gold" : value >= silver ? "Silver" : value >= bronze ? "Bronze" : string.Empty;
        }

        internal static BadgeProgress Tagger(SessionRecord record) => new BadgeProgress("Tagger", record.Tags, 10, 100, 1000);

        internal static BadgeProgress Explorer(SessionRecord record) => new BadgeProgress("Explorer", record.Distance, 1000, 10000, 100000);

        internal static BadgeProgress Survivor(SessionRecord record) => new BadgeProgress("Survivor", record.BestRun, 30, 120, 300);
    }
}
