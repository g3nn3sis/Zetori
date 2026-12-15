// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared;
using Zetori.Base;

namespace Zetori.UI.Tips
{
    internal static class TipsSeen
    {
        private const string InGamePanelOpenedLine = "InGamePanelOpened";
        private const string TourPendingLine = "TourPending";

        private static readonly HashSet<string> lines = new HashSet<string>(StringComparer.Ordinal);
        private static bool loaded;

        internal static bool InGamePanelOpened => Has(InGamePanelOpenedLine);

        internal static bool TourPending => Has(TourPendingLine);

        internal static void MarkInGamePanelOpened() => Set(InGamePanelOpenedLine, true);

        internal static void MarkTourPending() => Set(TourPendingLine, true);

        internal static void MarkTourFinished() => Set(TourPendingLine, false);

        internal static bool Contains(string line) => Has(line);

        internal static void Add(string line) => Set(line, true);

        internal static void AddAll(IEnumerable<string> newLines)
        {
            EnsureLoaded();
            bool changed = false;
            foreach (string line in newLines) changed |= lines.Add(line);
            if (changed) Save();
        }

        private static bool Has(string line)
        {
            EnsureLoaded();
            return lines.Contains(line);
        }

        private static void Set(string line, bool present)
        {
            if (Has(line) == present) return;
            if (present) lines.Add(line);
            else lines.Remove(line);
            Save();
        }

        private static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                if (!File.Exists(DataFolders.TipsSeen)) return;
                foreach (string line in File.ReadAllLines(DataFolders.TipsSeen))
                    if (line.Trim().Length > 0) lines.Add(line.Trim());
            }
            catch (Exception e) { Log.Exception(e, "Reading the tips already seen failed"); }
        }

        private static void Save()
        {
            try
            {
                Directory.CreateDirectory(DataFolders.Root);
                AtomicFile.WriteAllLines(DataFolders.TipsSeen, lines.OrderBy(line => line, StringComparer.Ordinal));
            }
            catch (Exception e) { Log.Exception(e, "Saving the tips already seen failed"); }
        }
    }
}
