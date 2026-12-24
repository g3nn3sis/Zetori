// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.UI.Gradients;
using UnityEngine;

namespace Zetori.UI.Panels.Controls
{
    internal sealed class GradientControls
    {
        private const string SelectedMarker = "> ";
        private const string PickerHelp = "The selected gradient colour. Drag on the wheel for the shade and along the bar for brightness.";
        private const string StopHelp = "Select this colour to change it with the colour wheel below.";
        private const string RemoveHelp = "Remove this colour from the gradient.";
        private const string PresetHelp = "Replace the gradient with this preset's colours.";
        private const string SaveHelp = "Keep the current gradient in the saved list below, up to 12.";
        private const string LoadSavedHelp = "Load this saved gradient.";
        private const string RemoveSavedHelp = "Remove this saved gradient.";
        private const int SavedSwatchLimit = 5;

        private static readonly GradientDirection[] Directions = (GradientDirection[])Enum.GetValues(typeof(GradientDirection));

        private readonly List<Color> editing = new List<Color>();
        private readonly Action[] select = new Action[PanelGradient.MaximumStops];
        private readonly Action[] remove = new Action[PanelGradient.MaximumStops];
        private readonly Action[] applyPreset = new Action[GradientPresets.All.Length];
        private readonly Action[] applySaved = new Action[SavedGradients.Maximum];
        private readonly Action[] savedRows = new Action[SavedGradients.Maximum];
        private readonly Action drawPresets;
        private readonly Action saveGradient = SavedGradients.SaveCurrent;
        private readonly Action add;
        private readonly Action nextDirection;
        private readonly Action previousDirection;
        private int selected;
        private IPanelSurface? drawing;
        private int drawingStop;
        private Vector2 presetScroll;

        internal GradientControls()
        {
            for (int i = 0; i < PanelGradient.MaximumStops; i++)
            {
                int index = i;
                select[i] = () => selected = index;
                remove[i] = () => Remove(index);
            }
            for (int i = 0; i < GradientPresets.All.Length; i++)
            {
                int index = i;
                applyPreset[i] = () => CasterConfig.PanelGradientColors.Value = GradientPresets.All[index].Colors;
            }
            for (int i = 0; i < SavedGradients.Maximum; i++)
            {
                int index = i;
                applySaved[i] = () => SavedGradients.Apply(index);
                savedRows[i] = () => DrawSaved(index);
            }
            drawPresets = DrawPresetButtons;
            add = Add;
            nextDirection = () => StepDirection(1);
            previousDirection = () => StepDirection(-1);
        }

        internal void Draw(IPanelSurface panel)
        {
            CasterConfig.PanelGradient.Value = panel.Toggle("Panel Gradient", CasterConfig.PanelGradient.Value);
            panel.Hint(CasterConfig.PanelGradient);
            if (!CasterConfig.PanelGradient.Value) return;
            if (panel is Panel desktop && PanelGradient.Active)
            {
                Rect preview = desktop.Reserve(24f);
                if (Event.current.type == EventType.Repaint) PanelGradient.Ramp.DrawRect(preview, preview, 1f);
                Panel.CustomHint(preview, "The headset and HUD editor use the full gradient. Desktop borders blend the first and last colours horizontally.");
            }
            panel.Button($"Direction: {DirectionName(CasterConfig.PanelGradientDirection.Value)}", nextDirection, previousDirection);
            panel.Hint("Which way the gradient runs in the headset and HUD editor. Right click to step back.");
            CasterConfig.PanelGradientAnimated.Value = panel.Toggle("Animate Gradient", CasterConfig.PanelGradientAnimated.Value);
            panel.Hint(CasterConfig.PanelGradientAnimated);
            Load();
            selected = Mathf.Clamp(selected, 0, editing.Count - 1);
            drawing = panel;
            try
            {
                for (int i = 0; i < editing.Count; i++)
                {
                    drawingStop = i;
                    panel.HorizontalArea(DrawStop);
                }
            }
            finally { drawing = null; }
            panel.Button("Add Color", add, editing.Count < PanelGradient.MaximumStops);
            panel.Hint($"Add another colour to the end of the gradient, up to {PanelGradient.MaximumStops}.");
            Color picked = panel.ColorPicker(editing[selected]);
            panel.Hint(PickerHelp);
            if (picked != editing[selected])
            {
                editing[selected] = picked;
                PanelGradient.Save(editing);
            }
            DrawLibrary(panel);
        }

        private void DrawLibrary(IPanelSurface panel)
        {
            drawing = panel;
            try
            {
                presetScroll = panel.ScrollArea(presetScroll, Panel.ListHeight, GradientPresets.All.Length, drawPresets);
                panel.Button("Save Gradient", saveGradient, SavedGradients.CanSaveCurrent);
                panel.Hint(SaveHelp);
                for (int i = 0; i < SavedGradients.Count; i++) panel.HorizontalArea(savedRows[i]);
            }
            finally { drawing = null; }
        }

        private void DrawPresetButtons()
        {
            IPanelSurface panel = drawing!;
            for (int i = 0; i < GradientPresets.All.Length; i++)
            {
                panel.Button(GradientPresets.All[i].Name, applyPreset[i]);
                panel.Hint(PresetHelp);
            }
        }

        private void DrawSaved(int index)
        {
            IPanelSurface panel = drawing!;
            panel.Button($"{(SavedGradients.IsCurrent(index) ? SelectedMarker : string.Empty)}Saved {index + 1}", applySaved[index]);
            panel.Hint(LoadSavedHelp);
            Color[] colors = SavedGradients.Colors(index);
            for (int i = 0; i < colors.Length && i < SavedSwatchLimit; i++) panel.ColorSwatch(colors[i]);
            panel.Button("x", () => panel.Confirm("Remove Saved Gradient", $"Saved {index + 1} is removed from your saved gradients. Undo in Interface brings it back.", () => SavedGradients.Delete(index)));
            panel.Hint(RemoveSavedHelp);
        }

        private void DrawStop()
        {
            IPanelSurface panel = drawing!;
            int index = drawingStop;
            panel.Button($"{(index == selected ? SelectedMarker : string.Empty)}Color {index + 1}", select[index]);
            panel.Hint(StopHelp);
            panel.ColorSwatch(editing[index]);
            panel.Button("x", remove[index], editing.Count > PanelGradient.MinimumStops);
            panel.Hint(RemoveHelp);
        }

        private void Load()
        {
            editing.Clear();
            editing.AddRange(PanelGradient.Stops);
            while (editing.Count < PanelGradient.MinimumStops) editing.Add(editing.Count == 0 ? (Color)ColorSpace.Current.Color : Color.white);
        }

        private void Add()
        {
            Load();
            if (editing.Count >= PanelGradient.MaximumStops) return;
            editing.Add(editing[editing.Count - 1]);
            selected = editing.Count - 1;
            PanelGradient.Save(editing);
        }

        private void Remove(int index)
        {
            Load();
            if (editing.Count <= PanelGradient.MinimumStops || index >= editing.Count) return;
            editing.RemoveAt(index);
            if (selected >= index && selected > 0) selected--;
            PanelGradient.Save(editing);
        }

        private static void StepDirection(int step)
        {
            int index = Array.IndexOf(Directions, CasterConfig.PanelGradientDirection.Value);
            CasterConfig.PanelGradientDirection.Value = Directions[(index + step + Directions.Length) % Directions.Length];
        }

        private static string DirectionName(GradientDirection direction) => direction switch
        {
            GradientDirection.Vertical => "Vertical",
            GradientDirection.DiagonalDown => "Diagonal Down",
            GradientDirection.DiagonalUp => "Diagonal Up",
            _ => "Horizontal"
        };
    }
}
