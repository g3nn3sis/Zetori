// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.SavedLooks;

namespace Zetori.UI.Sections
{
    internal sealed class LookPresetsSection
    {
        private const int NameLength = 24;

        private Vector2 scroll;
        private string name = string.Empty;
        private string? renaming;
        private string renameText = string.Empty;

        internal static string Summary() => LookPresets.Names.Length == 0 ? "None saved" : $"{LookPresets.Names.Length} saved";

        internal void Draw(IControlSurface surface)
        {
            string[] looks = LookPresets.Names;
            name = surface.TextField(name, NameLength, Presets.Typed);
            surface.Hint("Type a name for the look to save.");
            string target = name.Trim();
            bool exists = looks.Contains(target, StringComparer.OrdinalIgnoreCase);
            surface.Button(exists ? "Update Look" : "Save Look", () => ConfirmSave(surface, target, exists), LookPresets.IsAllowed(target));
            surface.Hint("Save your ZFX and Skies settings together under the name above. Main presets leave both alone.");
            if (looks.Length == 0)
            {
                surface.Label("No looks saved.");
                return;
            }
            scroll = surface.ScrollArea(scroll, DesktopSurface.ListHeight, looks.Length, () =>
            {
                foreach (string look in looks)
                {
                    if (look == renaming) DrawRenameRow(surface, look);
                    else DrawLookRow(surface, look);
                }
            });
        }

        private void DrawLookRow(IControlSurface surface, string look)
        {
            using (surface.Row())
            {
                surface.Button(look, () => Load(look), () => BeginRename(look));
                surface.Hint("Use this look for ZFX and Skies. Right click to rename it.");
                surface.Button("x", () => surface.Confirm("Delete Look", $"The look \"{look}\" is deleted for good. This can't be undone.", () => LookPresets.Delete(look)));
                surface.Hint("Delete this look.");
            }
        }

        private void DrawRenameRow(IControlSurface surface, string look)
        {
            using (surface.Row())
            {
                renameText = surface.TextField(renameText, NameLength, Presets.Typed);
                surface.Hint("Type a new name for this look.");
                surface.Button("Save", () => CommitRename(look), LookPresets.IsAllowed(renameText.Trim()));
                surface.Hint("Save the new look name.");
                surface.Button("x", () => renaming = null);
                surface.Hint("Cancel renaming.");
            }
        }

        private static void ConfirmSave(IControlSurface surface, string look, bool exists) => surface.ConfirmIf(exists, "Update Look",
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
