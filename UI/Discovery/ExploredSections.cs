// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.UI.Onboarding;
using Zetori.Base.Config;
using Zetori.Replay.Storage;
using Zetori.UI.Sections;
using Zetori.UI.Tips;
using Zetori.Base.Config.Keys;

namespace Zetori.UI.Discovery
{
    internal static class ExploredSections
    {
        private static readonly DiscoveryTracker<SectionId> Tracker = new DiscoveryTracker<SectionId>(
            TipsSeen.History, Enumerable.Range(0, (int)SectionId.Count).Select(i => (SectionId)i), WasUsedBefore);

        internal static int ExploredThisLaunch => Tracker.ExploredThisLaunch;

        internal static bool IsExplored(SectionId id) => Tracker.IsExplored(id);

        internal static void MarkExplored(SectionId id) => Tracker.MarkExplored(id);

        internal static bool ShowsMarker(SectionId id) =>
            CasterConfig.FeatureHints.Value && id < SectionId.Count && id != SectionId.Main && !SectionCatalog.Unmarked(id) && !IsExplored(id);

        private static bool WasUsedBefore(SectionId id) =>
            id == SectionId.Main || HasChangedSetting(id) || id switch
            {
                SectionId.AutoRef => HasChangedAutoRefSetting(),
                SectionId.Keybinds => HasChangedKeyBind(),
                SectionId.Presets => HasSavedPreset(),
                SectionId.Replay => HasSavedReplay(),
                _ => false
            };

        private static bool HasChangedAutoRefSetting()
        {
            foreach (SectionId part in SectionCatalog.AutoRefParts)
                if (HasChangedSetting(part)) return true;
            return false;
        }

        private static bool HasChangedKeyBind()
        {
            foreach (KeyBind bind in KeyBinds.All)
                if (!Equals(bind.Entry.BoxedValue, bind.Entry.DefaultValue)) return true;
            return false;
        }

        private static bool HasSavedPreset() => Presets.Names().Length > 0;

        private static bool HasSavedReplay() => ReplayFile.Names().Length > 0;

        private static bool HasChangedSetting(SectionId id)
        {
            foreach (ConfigEntryBase entry in SectionSettings.For(id))
                if (!Equals(entry.BoxedValue, entry.DefaultValue)) return true;
            return false;
        }
    }
}
