// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Styling
{
    internal sealed class ThemeEditor
    {
        private static readonly string[] Colors = { "Accent", "Secondary", "Background", "Button", "Field", "Text" };
        private static readonly string[] SelectedColors = Array.ConvertAll(Colors, name => $"[ {name} ]");
        private readonly Action[] selectColor;
        private readonly Action applyFont;
        private readonly Action loadIcons;
        private readonly Action importTheme;
        private readonly Action exportTheme;
        private readonly Theme theme;
        private readonly string[] fontNames;
        private readonly string[] fontLabels;
        private string path;
        private string family;
        private string directory = string.Empty;
        private string status = string.Empty;
        private int selected;

        public ThemeEditor(Theme theme, string? path = null, IReadOnlyList<(string Name, string Label)>? fonts = null)
        {
            this.theme = theme ?? throw new ArgumentNullException(nameof(theme));
            this.path = path ?? string.Empty;
            fontNames = new string[(fonts?.Count ?? 0) + 1];
            fontLabels = new string[fontNames.Length];
            fontNames[0] = string.Empty;
            fontLabels[0] = "Default";
            for (int i = 1; i < fontNames.Length; i++) (fontNames[i], fontLabels[i]) = fonts![i - 1];
            family = InstalledFamily();
            selectColor = new Action[Colors.Length];
            for (int i = 0; i < Colors.Length; i++)
            {
                int index = i;
                selectColor[i] = () => selected = index;
            }
            applyFont = () => theme.FontName = family;
            loadIcons = LoadIcons;
            importTheme = ImportTheme;
            exportTheme = ExportTheme;
        }

        public void Draw(IPanelSurface panel)
        {
            DrawColors(panel);
            theme.Gradient = panel.Toggle("Gradient", theme.Gradient);
            panel.Hint("Blend the accent and secondary colors.");
            theme.Animated = panel.Toggle("Animate gradient", theme.Animated);
            panel.Hint("Move the gradient across the desktop panels.");
            theme.Glass = panel.Toggle("Translucent glass", theme.Glass);
            panel.Hint("Let the scene show through the panel background.");
            theme.Compact = panel.Toggle("Compact layout", theme.Compact);
            panel.Hint("Reduce control heights and spacing.");
            theme.Opacity = panel.Slider("Opacity", theme.Opacity, 0.1f, 1f);
            panel.Hint("Adjust the opacity of desktop panels.");
            theme.AnimationSpeed = panel.Slider("Animation speed", theme.AnimationSpeed, 0.1f, 4f);
            panel.Hint("Set the speed of desktop animations.");
            theme.CornerRadius = Mathf.RoundToInt(panel.Slider("Panel radius", theme.CornerRadius, 0f, 24f, "F0", step: 1f));
            panel.Hint("Round the corners of desktop panels.");
            theme.ControlRadius = Mathf.RoundToInt(panel.Slider("Control radius", theme.ControlRadius, 0f, 12f, "F0", step: 1f));
            panel.Hint("Round the corners of buttons and fields.");
            theme.FontSize = Mathf.RoundToInt(panel.Slider("Font size", theme.FontSize, 9f, 32f, "F0", step: 1f));
            panel.Hint("Set the desktop text size.");
            DrawFont(panel);
            DrawFiles(panel);
        }

        private void DrawFont(IPanelSurface panel)
        {
            int current = Array.IndexOf(fontNames, theme.FontName);
            int chosen = panel.Choice("Font", current, fontLabels);
            panel.Hint("Choose one of the listed fonts for the desktop panels.");
            if (chosen != current)
            {
                theme.FontName = fontNames[chosen];
                family = string.Empty;
            }
            panel.Label("Installed font family (blank for default)");
            family = panel.TextField(family, 256);
            panel.Hint("Enter the name of a font installed on this computer.");
            panel.Button("Apply font", applyFont);
            panel.Hint("Preview this font on desktop panels.");
        }

        private string InstalledFamily() => Array.IndexOf(fontNames, theme.FontName) < 0 ? theme.FontName : string.Empty;

        private void DrawColors(IPanelSurface panel)
        {
            theme.DrawGradient(GUILayoutUtility.GetRect(1f, 8f, GUILayout.ExpandWidth(true)));
            for (int start = 0; start < Colors.Length; start += 3)
            {
                using (panel.Row())
                {
                    for (int i = start; i < start + 3; i++)
                    {
                        panel.Button(i == selected ? SelectedColors[i] : Colors[i], selectColor[i]);
                        panel.Hint("Choose which theme color to adjust.");
                    }
                }
            }
            Color value = selected switch
            {
                0 => theme.Accent,
                1 => theme.Secondary,
                2 => theme.Background,
                3 => theme.Button,
                4 => theme.Field,
                _ => theme.Text
            };
            panel.ColorSwatch(value);
            value.r = panel.Slider("Red", value.r, 0f, 1f);
            panel.Hint("Adjust the red channel of the selected color.");
            value.g = panel.Slider("Green", value.g, 0f, 1f);
            panel.Hint("Adjust the green channel of the selected color.");
            value.b = panel.Slider("Blue", value.b, 0f, 1f);
            panel.Hint("Adjust the blue channel of the selected color.");
            value.a = panel.Slider("Alpha", value.a, 0f, 1f);
            panel.Hint("Adjust the opacity of the selected color.");
            switch (selected)
            {
                case 0: theme.Accent = value; break;
                case 1: theme.Secondary = value; break;
                case 2: theme.Background = value; break;
                case 3: theme.Button = value; break;
                case 4: theme.Field = value; break;
                case 5: theme.Text = value; break;
            }
        }

        private void DrawFiles(IPanelSurface panel)
        {
            panel.Label("Icon pack folder");
            directory = panel.TextField(directory, int.MaxValue);
            panel.Hint("Enter the folder containing your PNG icons.");
            panel.Label("Theme file (.xml)");
            path = panel.TextField(path, int.MaxValue);
            panel.Hint("Choose a file path for importing or exporting a theme.");
            try
            {
                panel.Button("Load PNG icons", loadIcons);
                panel.Hint("Load icons from the icon pack folder.");
                using (panel.Row())
                {
                    panel.Button("Import theme", importTheme);
                    panel.Hint("Replace the preview with the selected theme file.");
                    panel.Button("Export theme", exportTheme);
                    panel.Hint("Write the preview to the selected theme file.");
                }
            }
            catch (Exception error) when (!(error is ExitGUIException))
            {
                status = error.Message;
            }
            if (status.Length > 0) panel.Label(status);
        }

        private void LoadIcons()
        {
            theme.LoadIcons(directory);
            status = "Loaded icon pack";
        }

        private void ImportTheme()
        {
            theme.Import(path);
            family = InstalledFamily();
            status = "Imported theme";
        }

        private void ExportTheme()
        {
            if (!string.Equals(Path.GetExtension(path), ".xml", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Use an .xml file.");
            theme.Save(path);
            status = "Exported theme";
        }
    }
}
