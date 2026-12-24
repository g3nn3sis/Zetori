// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Zetori.Player;
using Zetori.Replay.Library;

namespace Zetori.UI.Panels.Library
{
    internal static class LibraryText
    {
        private const string Moment = "yyyy-MM-dd HH:mm";

        internal static string Summary(ReplayEntry entry)
        {
            if (ReplayLibrary.Catalog.IsUnreadable(entry.Name)) return "Could not be read";
            ReplayFacts facts = entry.Info.Facts;
            if (facts.Version == 0) return "Reading...";
            string players = facts.PlayerCount == 1 ? "1 player" : $"{facts.PlayerCount} players";
            string summary = $"{DisplayFormat.Clock(facts.Duration)}, {players}";
            return facts.Map.Length > 0 ? $"{summary}, {facts.Map}" : summary;
        }

        internal static string Stored(ReplayEntry entry) =>
            $"{DisplayFormat.FileSize(entry.Size)}, saved {Time(entry.Date)}";

        internal static string Contents(ReplayEntry entry)
        {
            ReplayFacts facts = entry.Info.Facts;
            var parts = new List<string>(3);
            if (facts.HasVoice) parts.Add("Voice");
            if (entry.HasCameraPath) parts.Add("Camera path");
            if (facts.HighlightCount > 0) parts.Add(facts.HighlightCount == 1 ? "1 highlight" : $"{facts.HighlightCount} highlights");
            if (!facts.Complete) parts.Add("Play it once to check for voice and highlights");
            return parts.Count > 0 ? string.Join(", ", parts) : "No voice, camera path or highlights";
        }

        internal static string Players(ReplayEntry entry) =>
            string.Join(", ", entry.Info.Facts.PlayerNames.Select(PlayerNames.Show));

        internal static string Opened(ReplayEntry entry) => entry.Info.Notes.LastOpenedTicks > 0
            ? $"Last opened {Time(new DateTime(entry.Info.Notes.LastOpenedTicks, DateTimeKind.Utc).ToLocalTime())}"
            : "Not opened yet";

        private static string Time(DateTime moment) => moment.ToString(Moment, CultureInfo.InvariantCulture);
    }
}
