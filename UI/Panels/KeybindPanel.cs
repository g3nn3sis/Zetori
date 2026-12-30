// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config.Keys;
using UnityEngine;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal sealed class KeybindPanel
    {
        private const float ListHeight = 264f;

        private readonly Action[] rebind;
        private Vector2 scroll;

        internal KeybindPanel()
        {
            rebind = new Action[KeyBinds.All.Length];
            for (int i = 0; i < rebind.Length; i++)
            {
                KeyBind bind = KeyBinds.All[i];
                rebind[i] = () => KeyBinds.ToggleListening(bind.Label, key => bind.Entry.Value = key);
            }
        }

        internal void Draw(IPanelSurface panel)
        {
            KeyBind[] binds = KeyBinds.All;
            DrawConflicts(panel);
            scroll = panel.ScrollArea(scroll, ListHeight, binds.Length, () =>
            {
                for (int i = 0; i < binds.Length; i++)
                {
                    panel.Button(KeyBinds.KeepListening(binds[i].Label) ? $"{binds[i].Label}: press a key" : $"{binds[i].Label}: {KeyNames.Of(binds[i].Entry.Value)}", rebind[i]);
                    panel.Hint(binds[i].Entry);
                }
            });
            panel.Button("Reset Keys", () => panel.Confirm("Reset Keys", $"Every key goes back to its default. {UndoHelp.Where} brings your keys back.", KeyBinds.ResetAll));
            panel.Hint("Put every key back to its default.");
        }

        internal static void DrawConflicts(IPanelSurface panel)
        {
            IReadOnlyList<string> conflicts = KeyConflicts.Current;
            if (conflicts.Count == 0) return;
            panel.Label(conflicts.Count == 1 ? "One key does two things at once:" : $"{conflicts.Count} keys do two things at once:");
            foreach (string conflict in conflicts) panel.Label(conflict);
        }
    }
}
