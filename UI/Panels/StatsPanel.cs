// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using UnityEngine;
using Zetori.History;
using Zetori.History.Profile;

namespace Zetori.UI.Panels
{
    internal static class StatsPanel
    {
        private const float MetresPerKilometre = 1000f;
        private const float ConfirmSeconds = 5f;
        private static float confirmUntil = float.NegativeInfinity;

        internal static void Draw(IPanelSurface panel)
        {
            if (SessionStats.ProfileUnavailable) panel.Label("Local profile could not be saved.");
            panel.Label(Summary());
            panel.Label($"Current run: {DisplayFormat.Clock(SessionStats.CurrentRun)}");
            panel.Hint("Time spent untagged while someone is tagged.");
            if (panel.Fold("This session")) panel.Indented(() => DrawSession(panel));
            if (panel.Fold("Badges")) panel.Indented(() => DrawBadges(panel));
            if (panel.Fold("Personal records")) panel.Indented(() => DrawRecords(panel));
            if (panel.Fold("Recent sessions")) panel.Indented(() => DrawRecent(panel));
        }

        private static void DrawSession(IPanelSurface panel)
        {
            panel.Label($"Time in rooms: {DisplayFormat.Clock(SessionStats.RoomSeconds)}");
            panel.Label($"Rooms joined: {SessionStats.RoomsJoined}");
            panel.Label($"Players met: {PlayerHistory.MetThisSession}");
            panel.Label($"Tags made: {SessionStats.TagsMade}");
            panel.Label($"Times tagged: {SessionStats.TimesTagged}");
            panel.Label($"Distance: {DistanceText(SessionStats.Distance)}");
            panel.Label($"Top speed: {DisplayFormat.Decimal(SessionStats.TopSpeed)} m/s");
            panel.Button("Reset session", SessionStats.Reset);
            panel.Hint("Save this session and start fresh. Your local records stay intact.");
        }

        private static void DrawRecords(IPanelSurface panel)
        {
            SessionRecord lifetime = SessionStats.History.Lifetime.Combine(SessionStats.Current);
            panel.Label($"Best run: {DisplayFormat.Clock(lifetime.BestRun)}");
            panel.Label($"Top speed: {DisplayFormat.Decimal(lifetime.TopSpeed)} m/s");
            panel.Label($"Total distance: {DistanceText(lifetime.Distance)}");
            panel.Label($"Hours in rooms: {(lifetime.Seconds / 3600).ToString("0.00", CultureInfo.InvariantCulture)}");
            panel.Label($"Tags made: {lifetime.Tags}");
            panel.Label($"Times tagged: {lifetime.Tagged}");
            panel.Label("Saved on this PC only.");
            panel.Button("Clear local profile", () => confirmUntil = Time.unscaledTime + ConfirmSeconds);
            panel.Hint("Erase this session, records, recent sessions and badges. Requires confirmation.");
            if (Time.unscaledTime < confirmUntil)
            {
                panel.Button("Erase all stats permanently", ConfirmClear);
                panel.Hint("Cannot be undone. Tracking starts again immediately.");
                panel.Button("Cancel", () => confirmUntil = float.NegativeInfinity);
                panel.Hint("Keep your profile.");
            }
            if (SessionStats.ClearFailed) panel.Label("Could not clear profile. Try again.");
        }

        private static void ConfirmClear()
        {
            if (Time.unscaledTime >= confirmUntil) return;
            confirmUntil = float.NegativeInfinity;
            SessionStats.ClearProfile();
        }

        private static void DrawBadges(IPanelSurface panel)
        {
            SessionRecord lifetime = SessionStats.History.Lifetime.Combine(SessionStats.Current);
            DrawBadge(panel, BadgeProgress.Tagger(lifetime), "tags");
            DrawBadge(panel, BadgeProgress.Explorer(lifetime), "m");
            DrawBadge(panel, BadgeProgress.Survivor(lifetime), "s untagged");
        }

        private static void DrawBadge(IPanelSurface panel, BadgeProgress badge, string unit)
        {
            panel.Label(badge.Earned.Length == 0 ? badge.Title : $"{badge.Title}  -  {badge.Earned}");
            panel.ProgressBar(badge.Fraction);
            panel.Hint("Earn bronze, silver and gold automatically as you play.");
            if (badge.Fraction < 1f)
                panel.Label($"{Math.Floor(badge.Value)} / {badge.Target} {unit}");
        }

        private static void DrawRecent(IPanelSurface panel)
        {
            var recent = SessionStats.History.Recent;
            if (recent.Count == 0)
            {
                panel.Label("Play in a room, then restart or reset to compare sessions.");
                return;
            }
            if (SessionStats.RoomSeconds >= 60 && recent[0].Seconds >= 60)
            {
                double change = SessionStats.Current.TagsPerHour - recent[0].TagsPerHour;
                panel.Label($"Tags/hour vs last: {change.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture)}");
            }
            float best = Math.Max(SessionStats.LongestRun, SessionStats.History.Lifetime.BestRun);
            foreach (SessionRecord record in recent)
            {
                string date = record.StartedUtc.ToLocalTime().ToString("dd MMM HH:mm", CultureInfo.InvariantCulture);
                panel.Label($"{date}   {record.Tags} tags");
                panel.Label($"Best run: {DisplayFormat.Clock(record.BestRun)}");
                if (best <= 0) continue;
                panel.ProgressBar(record.BestRun / best);
                panel.Hint("Longest run that session compared with your personal best.");
            }
        }

        internal static string ProfileSummary()
        {
            if (SessionStats.ProfileUnavailable) return "Local profile unavailable";
            SessionRecord lifetime = SessionStats.History.Lifetime.Combine(SessionStats.Current);
            return lifetime.Seconds > 0
                ? $"{lifetime.Tags} total tags, best {DisplayFormat.Clock(lifetime.BestRun)}"
                : "Join a room to start tracking";
        }

        internal static string Summary() => $"{SessionStats.TagsMade} tags, best run {DisplayFormat.Clock(SessionStats.LongestRun)}";

        private static string DistanceText(double metres) => metres >= MetresPerKilometre
            ? $"{(metres / MetresPerKilometre).ToString("0.00", CultureInfo.InvariantCulture)} km"
            : $"{metres.ToString("0", CultureInfo.InvariantCulture)} m";
    }
}
