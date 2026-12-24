// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.SavedLooks;

namespace Zetori.UI.Panels
{
    internal sealed class LookPresetsPanel
    {
        private const int NameLength = 24;

        private Vector2 scroll;
        private string name = string.Empty;
        private string? renaming;
        private string renameText = string.Empty;

        internal static string Summary() => LookPresets.Names.Length == 0 ? "None saved" : $"{LookPresets.Names.Length} saved";

        internal void Draw(IPanelSurface panel)
        {
            string[] looks = LookPresets.Names;
            name = panel.TextField(name, NameLength, Presets.Sanitize);
            panel.Hint("Type a name for the look to save.");
            string target = name.Trim();
            bool exists = looks.Contains(target, StringComparer.OrdinalIgnoreCase);
            panel.Button(exists ? "Update Look" : "Save Look", () => ConfirmSave(panel, target, exists), LookPresets.IsAllowed(target));
            panel.Hint("Save your ZFX and Skies settings together under the name above. Main presets leave both alone.");
            if (looks.Length == 0)
            {
                panel.Label("No looks saved.");
                return;
            }
            scroll = panel.ScrollArea(scroll, Panel.ListHeight, looks.Length, () =>
            {
                foreach (string look in looks)
                {
                    if (look == renaming) DrawRenameRow(panel, look);
                    else DrawLookRow(panel, look);
                }
            });
        }

        private void DrawLookRow(IPanelSurface panel, string look)
        {
            using (panel.Row())
            {
                panel.Button(look, () => Load(look), () => BeginRename(look));
                panel.Hint("Use this look for ZFX and Skies. Right click to rename it.");
                panel.Button("x", () => panel.Confirm("Delete Look", $"The look \"{look}\" is deleted for good. This can't be undone.", () => LookPresets.Delete(look)));
                panel.Hint("Delete this look.");
            }
        }

        private void DrawRenameRow(IPanelSurface panel, string look)
        {
            using (panel.Row())
            {
                renameText = panel.TextField(renameText, NameLength, Presets.Sanitize);
                panel.Hint("Type a new name for this look.");
                panel.Button("Save", () => CommitRename(look), LookPresets.IsAllowed(renameText.Trim()));
                panel.Hint("Save the new look name.");
                panel.Button("x", () => renaming = null);
                panel.Hint("Cancel renaming.");
            }
        }

        private static void ConfirmSave(IPanelSurface panel, string look, bool exists) => panel.ConfirmIf(exists, "Update Look",
            $"The saved look \"{look}\" is replaced with your current ZFX and Skies settings. This can't be undone.", () => LookPresets.Save(look));

        private void Load(string look)
        {
            if (LookPresets.Load(look)) name = look;
        }

        private void BeginRename(string look)
        {
            renaming = look;
            renameText = look;
        }

        private void CommitRename(string look)
        {
            string newName = renameText.Trim();
            if (newName != look && !LookPresets.Rename(look, newName)) return;
            if (name == look) name = newName;
            renaming = null;
        }
    }
}
