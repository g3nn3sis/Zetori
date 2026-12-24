// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Layouts;
using Zetori.UI.Desktop.Workspace.Popups;
using Zetori.UI.Toasts;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class PanelList
    {
        private readonly DockUI dock;
        private readonly List<PanelRegistration> rows = new();
        private readonly Action reset, saveAs;
        private IReadOnlyList<string> names = Array.Empty<string>();

        internal PanelList(DockUI owner)
        {
            dock = owner;
            reset = () => dock.Confirm(new Confirmation("Reset Layout", "Every panel goes back to where it started. Named layouts you saved are kept.", dock.ResetLayout));
            saveAs = () => dock.Later(SaveAs);
        }

        internal void Draw(IPanelSurface panel)
        {
            if (Event.current.type == EventType.Layout)
            {
                dock.ListPanels(rows);
                names = dock.Layouts.Names;
            }
            foreach (var row in rows)
            {
                bool open = dock.IsOpen(row);
                if (panel.Toggle(row.Options.Title, open, interactable: !open || dock.MayClose(row)) != open) Ask(row);
            }
            if (rows.Count > 0) panel.Separator();
            DrawLayouts(panel);
            panel.Button("Reset layout", reset);
        }

        private void DrawLayouts(IPanelSurface panel)
        {
            if (names.Count > 0) panel.Heading("Layouts");
            foreach (string name in names)
            {
                if (panel is not PanelWindow view) panel.Button(name, null, false);
                else if (view.LayoutRow(name, out Rect? menu)) Use(name);
                else if (menu is { } area) ShowMenu(view, name, area);
            }
            panel.Button("Save layout as", saveAs);
        }

        private void Ask(PanelRegistration row) => dock.Later(() => Switch(row));

        private void Switch(PanelRegistration row)
        {
            if (row.Removed) return;
            if (dock.IsOpen(row)) dock.CloseByPlayer(row);
            else dock.OpenPanel(row.Id);
        }

        private void Use(string name) => dock.Later(() => Report(dock.Layouts.Use(name), "The layout could not be loaded."));

        private void Save(string name) => Report(dock.Layouts.TrySave(name), "The layout could not be saved.");

        private static void Report(bool done, string failure)
        {
            if (!done) Toast.Show(ToastTopic.Presets, failure, ToastKind.Warning);
        }

        private void ShowMenu(PanelWindow view, string name, Rect area)
        {
            var theme = view.CurrentTheme;
            var entries = new[]
            {
                new MenuEntry("Use", () => Use(name)),
                new MenuEntry("Save over", () => dock.Confirm(new Confirmation("Replace Layout", $"The saved layout \"{name}\" is replaced with how your panels are now. This can't be undone.", () => Save(name)))),
                new MenuEntry("Delete", () => dock.Confirm(new Confirmation("Delete Layout", $"The saved layout \"{name}\" is deleted for good. This can't be undone.",
                    () => Report(dock.Layouts.TryDelete(name), "The layout could not be deleted."))))
            };
            dock.Later(() => dock.ShowMenu(entries, area, theme));
        }

        private void SaveAs()
        {
            string typed = "";
            dock.ShowDialog(new Dialog("Save layout", panel =>
                {
                    panel.Label("Name");
                    typed = panel.TextField(typed, LayoutNames.Longest);
                    if (dock.Layouts.Contains(typed.Trim())) panel.Label("This replaces the layout you saved under this name.");
                })
                .AddButton("Cancel", null, DialogRole.Cancel)
                .AddButton("Save", () => Save(typed.Trim()), DialogRole.Default, () => LayoutNames.IsUsable(typed.Trim())));
        }
    }
}
