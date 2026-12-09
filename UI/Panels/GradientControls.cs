// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using UnityEngine;

namespace Zetori.UI.Panels
{
    internal sealed class GradientControls
    {
        private const string SelectedMarker = "> ";
        private const string PickerHelp = "The selected gradient colour. Drag on the wheel for the shade and along the bar for brightness.";
        private const string StopHelp = "Select this colour to change it with the colour wheel below.";
        private const string RemoveHelp = "Remove this colour from the gradient.";

        private static readonly GradientDirection[] Directions = (GradientDirection[])Enum.GetValues(typeof(GradientDirection));

        private readonly List<Color> editing = new List<Color>();
        private readonly Action[] select = new Action[PanelGradient.MaximumStops];
        private readonly Action[] remove = new Action[PanelGradient.MaximumStops];
        private readonly Action add;
        private readonly Action nextDirection;
        private readonly Action previousDirection;
        private int selected;
        private IPanelSurface? drawing;
        private int drawingStop;

        internal GradientControls()
        {
            for (int i = 0; i < PanelGradient.MaximumStops; i++)
            {
                int index = i;
                select[i] = () => selected = index;
                remove[i] = () => Remove(index);
            }
            add = Add;
            nextDirection = () => StepDirection(1);
            previousDirection = () => StepDirection(-1);
        }

        internal void Draw(IPanelSurface panel)
        {
            CasterConfig.PanelGradient.Value = panel.Toggle("Panel Gradient", CasterConfig.PanelGradient.Value);
            panel.Hint(CasterConfig.PanelGradient);
            if (!CasterConfig.PanelGradient.Value) return;
            panel.Button($"Direction: {DirectionName(CasterConfig.PanelGradientDirection.Value)}", nextDirection, previousDirection);
            panel.Hint("Which way the gradient runs across each panel. Right click to step back.");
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
            if (picked == editing[selected]) return;
            editing[selected] = picked;
            PanelGradient.Save(editing);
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
