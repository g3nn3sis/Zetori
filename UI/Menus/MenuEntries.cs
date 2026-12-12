// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine.InputSystem;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.Hud;
using Zetori.Hud.Editing;

namespace Zetori.UI.Menus
{
    internal static class MenuEntries
    {
        internal static MenuEntry[] ForGroup(PanelGroup group, PanelOrchestrator host)
        {
            var entries = new List<MenuEntry>();
            foreach (PanelId id in group.Panels)
            {
                if (PanelCatalog.IsAutoRefPart(id) && !PanelVisibility.IsShown(id)) continue;
                PanelId target = id;
                entries.Add(new MenuEntry(PanelCatalog.Title(id), () => host.Reveal(target), PanelCatalog.Description(id), icon: PanelCatalog.Icon(id)));
            }
            return entries.ToArray();
        }

        internal static MenuEntry[] ForView(PanelOrchestrator host) => new[]
        {
            new MenuEntry("Search", host.OpenSearch, shortcut: ShortcutOf(CasterConfig.SearchKey)),
            new MenuEntry("Edit HUD Layout", HudEditor.Toggle, shortcut: ShortcutOf(CasterConfig.EditHudKey)),
            new MenuEntry("Hide Broadcast HUD", BroadcastHud.Toggle, shortcut: ShortcutOf(CasterConfig.HideBroadcastHudKey)),
            new MenuEntry("Collapse All Panels", host.CollapseAll, separatorBefore: true),
            new MenuEntry("Reset Layout", host.ResetLayout),
            new MenuEntry("Hide Panels", () => CoreUI.Visible = false, shortcut: ShortcutOf(CasterConfig.MenuKey))
        };

        private static string ShortcutOf(ConfigEntry<Key> entry) => entry.Value == Key.None ? string.Empty : KeyNames.Of(entry.Value);
    }
}
