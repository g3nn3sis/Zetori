// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;

namespace Zetori.UI.Panels.Controls
{
    internal sealed class CustomColorControls
    {
        private const string SaveHelp = "Keep the current Custom colour in the saved list below, up to 12.";
        private const string UseHelp = "Use this saved colour.";
        private const string RemoveHelp = "Remove this saved colour.";

        private readonly Action[] apply = new Action[SavedColors.Maximum];
        private readonly Action save = SavedColors.SaveCurrent;
        private readonly Action[] rows = new Action[SavedColors.Maximum];
        private IPanelSurface? drawing;

        internal CustomColorControls()
        {
            for (int i = 0; i < SavedColors.Maximum; i++)
            {
                int index = i;
                apply[i] = () => SavedColors.Apply(index);
                rows[i] = () => DrawRow(index);
            }
        }

        internal void Draw(IPanelSurface panel)
        {
            ColorControls.Draw(panel, CasterConfig.CustomThemeRed, CasterConfig.CustomThemeGreen, CasterConfig.CustomThemeBlue, "The Custom theme colour. Drag on the wheel for the shade and along the bar for brightness.");
            panel.Button("Save Color", save, SavedColors.CanSaveCurrent);
            panel.Hint(SaveHelp);
            drawing = panel;
            try
            {
                for (int i = 0; i < SavedColors.Count; i++) panel.HorizontalArea(rows[i]);
            }
            finally { drawing = null; }
        }

        private void DrawRow(int index)
        {
            IPanelSurface panel = drawing!;
            panel.ColorSwatch(SavedColors.ColorAt(index));
            panel.Button(SavedColors.Label(index), apply[index]);
            panel.Hint(UseHelp);
            panel.Button("x", () => panel.Confirm("Remove Saved Color", $"{SavedColors.Label(index)} is removed from your saved colours. Undo in Interface brings it back.", () => SavedColors.Delete(index)));
            panel.Hint(RemoveHelp);
        }
    }
}
