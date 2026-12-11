// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.Replay.Storage;
using Zetori.UI.Tips;

namespace Zetori.UI.Discovery
{
    internal static class ExploredPanels
    {
        private const string LinePrefix = "Explored:";
        private const string SeededLine = "ExploredSeeded";

        private static readonly bool[] explored = new bool[(int)PanelId.Count];
        private static bool loaded;

        internal static int ExploredThisLaunch { get; private set; }

        internal static bool IsExplored(PanelId id)
        {
            EnsureLoaded();
            return id >= PanelId.Count || explored[(int)id];
        }

        internal static void MarkExplored(PanelId id)
        {
            if (id >= PanelId.Count || IsExplored(id)) return;
            explored[(int)id] = true;
            TipsSeen.Add(LinePrefix + id);
            ExploredThisLaunch++;
        }

        internal static bool ShowsMarker(PanelId id) =>
            CasterConfig.FeatureHints.Value && id < PanelId.Count && id != PanelId.Main && !PanelCatalog.OpensHidden(id) && !IsExplored(id);

        private static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            for (int i = 0; i < explored.Length; i++) explored[i] = TipsSeen.Contains(LinePrefix + (PanelId)i);
            if (!TipsSeen.Contains(SeededLine)) SeedExisting();
        }

        private static void SeedExisting()
        {
            var lines = new List<string> { SeededLine };
            for (int i = 0; i < explored.Length; i++)
            {
                var id = (PanelId)i;
                if (explored[i] || !WasUsedBefore(id)) continue;
                explored[i] = true;
                lines.Add(LinePrefix + id);
            }
            TipsSeen.AddAll(lines);
        }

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
