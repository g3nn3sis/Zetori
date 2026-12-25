// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.UI.Onboarding;
using Zetori.Base.Config;
using Zetori.Replay.Storage;
using Zetori.UI.Tips;
using Zetori.Base.Config.Keys;

namespace Zetori.UI.Discovery
{
    internal static class ExploredPanels
    {
        private static readonly DiscoveryTracker<PanelId> Tracker = new DiscoveryTracker<PanelId>(
            TipsSeen.History, Enumerable.Range(0, (int)PanelId.Count).Select(i => (PanelId)i), WasUsedBefore);

        internal static int ExploredThisLaunch => Tracker.ExploredThisLaunch;

        internal static bool IsExplored(PanelId id) => Tracker.IsExplored(id);

        internal static void MarkExplored(PanelId id) => Tracker.MarkExplored(id);

        internal static bool ShowsMarker(PanelId id) =>
            CasterConfig.FeatureHints.Value && id < PanelId.Count && id != PanelId.Main && !PanelCatalog.OpensHidden(id) && PanelVisibility.InMode(id) && !IsExplored(id);

        private static bool WasUsedBefore(PanelId id) =>
            id == PanelId.Main || HasChangedSetting(id) || id switch
            {
                PanelId.AutoRef => HasChangedAutoRefSetting(),
                PanelId.Keybinds => HasChangedKeyBind(),
                PanelId.Presets => HasSavedPreset(),
                PanelId.Replay => HasSavedReplay(),
                _ => false
            };

        private static bool HasChangedAutoRefSetting()
        {
            foreach (PanelId part in PanelCatalog.AutoRefParts)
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

        private static bool HasChangedSetting(PanelId id)
        {
            foreach (ConfigEntryBase entry in PanelSettings.For(id))
                if (!Equals(entry.BoxedValue, entry.DefaultValue)) return true;
            return false;
        }
    }
}
