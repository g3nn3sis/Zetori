// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.UI.Gradients;
using UnityEngine;

namespace Zetori.UI.Sections.Controls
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
        private IControlSurface? drawing;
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

        internal void Draw(IControlSurface surface)
        {
            CasterConfig.PanelGradient.Value = surface.Toggle("Panel Gradient", CasterConfig.PanelGradient.Value);
            surface.Hint(CasterConfig.PanelGradient);
            if (!CasterConfig.PanelGradient.Value) return;
            if (surface is DesktopSurface desktop && PanelGradient.Active)
            {
                Rect preview = desktop.Reserve(24f);
                if (Event.current.type == EventType.Repaint) PanelGradient.Ramp.DrawRect(preview, preview, 1f);
                DesktopSurface.CustomHint(preview, "The gradient the headset menus and the HUD editor use.");
            }
            surface.Button($"Direction: {DirectionName(CasterConfig.PanelGradientDirection.Value)}", nextDirection, previousDirection);
            surface.Hint("Which way the gradient runs in the headset and HUD editor. Right click to step back.");
            CasterConfig.PanelGradientAnimated.Value = surface.Toggle("Animate Gradient", CasterConfig.PanelGradientAnimated.Value);
            surface.Hint(CasterConfig.PanelGradientAnimated);
            Load();
            selected = Mathf.Clamp(selected, 0, editing.Count - 1);
            drawing = surface;
            try
            {
                for (int i = 0; i < editing.Count; i++)
                {
                    drawingStop = i;
                    surface.HorizontalArea(DrawStop);
                }
            }
            finally { drawing = null; }
            surface.Button("Add Color", add, editing.Count < PanelGradient.MaximumStops);
            surface.Hint($"Add another colour to the end of the gradient, up to {PanelGradient.MaximumStops}.");
            Color picked = surface.ColorPicker(editing[selected]);
            surface.Hint(PickerHelp);
            if (picked != editing[selected])
            {
                editing[selected] = picked;
                PanelGradient.Save(editing);
            }
            DrawLibrary(surface);
        }

        private void DrawLibrary(IControlSurface surface)
        {
            drawing = surface;
            try
            {
                presetScroll = surface.ScrollArea(presetScroll, DesktopSurface.ListHeight, GradientPresets.All.Length, drawPresets);
                surface.Button("Save Gradient", saveGradient, SavedGradients.CanSaveCurrent);
                surface.Hint(SaveHelp);
                for (int i = 0; i < SavedGradients.Count; i++) surface.HorizontalArea(savedRows[i]);
            }
            finally { drawing = null; }
        }

        private void DrawPresetButtons()
        {
            IControlSurface surface = drawing!;
            for (int i = 0; i < GradientPresets.All.Length; i++)
            {
                surface.Button(GradientPresets.All[i].Name, applyPreset[i]);
                surface.Hint(PresetHelp);
            }
        }

        private void DrawSaved(int index)
        {
            IControlSurface surface = drawing!;
            surface.Button($"{(SavedGradients.IsCurrent(index) ? SelectedMarker : string.Empty)}Saved {index + 1}", applySaved[index]);
            surface.Hint(LoadSavedHelp);
            Color[] colors = SavedGradients.Colors(index);
            for (int i = 0; i < colors.Length && i < SavedSwatchLimit; i++) surface.ColorSwatch(colors[i]);
            surface.Button("x", () => surface.Confirm("Remove Saved Gradient", $"Saved {index + 1} is removed from your saved gradients. Undo in Settings brings it back.", () => SavedGradients.Delete(index)));
            surface.Hint(RemoveSavedHelp);
        }

        private void DrawStop()
        {
            IControlSurface surface = drawing!;
            int index = drawingStop;
            surface.Button($"{(index == selected ? SelectedMarker : string.Empty)}Color {index + 1}", select[index]);
            surface.Hint(StopHelp);
            surface.ColorSwatch(editing[index]);
            surface.Button("x", remove[index], editing.Count > PanelGradient.MinimumStops);
            surface.Hint(RemoveHelp);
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
