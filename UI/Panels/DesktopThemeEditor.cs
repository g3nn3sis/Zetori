// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Shared.Assets;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Icons;
using Zetori.UI.Onboarding;

namespace Zetori.UI.Panels
{
    internal static class DesktopThemeEditor
    {
        private const float SettingsHeight = 560f;
        private const float WindowMargin = 96f;
        private static readonly string SavedPath = Path.Combine(DataFolders.Configs, "DesktopTheme.xml");
        private static Theme? saved;
        private static Theme? preview;
        private static ThemeEditor? editor;
        private static Vector2 scroll;
        private static PromptWindow? window;
        private static Action? drawSettings;
        private static bool apply;
        private static bool cancel;
        private static string status = string.Empty;

        internal static bool Visible
        {
            get => editor != null;
            set
            {
                if (value == Visible) return;
                if (value) Open();
                else EndPreview();
            }
        }

        internal static void Sync()
        {
            if (CasterConfig.DesktopThemeEnabled.Value && saved == null)
            {
                try
                {
                    saved = Theme.Load(SavedPath);
                    saved.FontSource = DesktopFonts.Find;
                }
                catch (Exception error)
                {
                    CasterConfig.DesktopThemeEnabled.Value = false;
                    Log.Exception(error, "Unable to load saved desktop theme");
                }
            }
            DesktopHost.Instance.SetTheme(preview ?? (CasterConfig.DesktopThemeEnabled.Value ? saved : null));
            window?.Tick(Time.unscaledDeltaTime);
            ApplyChoice();
        }

        private static void ApplyChoice()
        {
            bool save = apply;
            bool discard = cancel;
            apply = cancel = false;
            if (window == null) return;
            if (save) Save();
            else if (discard) EndPreview();
        }

        private static void Save()
        {
            try { preview!.Save(SavedPath); }
            catch (Exception error)
            {
                status = error.Message;
                scroll = Vector2.zero;
                return;
            }
            saved?.Dispose();
            saved = preview;
            preview = null;
            CasterConfig.DesktopThemeEnabled.Value = true;
            EndPreview();
        }

        private static void Open()
        {
            preview = new Theme
            {
                Accent = ColorSpace.Current.Color,
                FontSize = 11,
                Compact = CasterConfig.CompactPanels.Value,
                Opacity = CasterConfig.PanelOpacity.Value,
                FontSource = DesktopFonts.Find
            };
            status = string.Empty;
            if (File.Exists(SavedPath))
            {
                try { preview.Import(SavedPath); }
                catch (Exception error) { status = error.Message; }
            }
            editor = new ThemeEditor(preview, Path.Combine(DataFolders.Root, "Theme.xml"), Fonts());
            apply = cancel = false;
            var panel = DesktopHost.Create(Mathf.Min(PromptWindow.Width, UiScale.Width), "Desktop Theme Editor", IconGlyph.Sliders, preview.Accent);
            window = new PromptWindow(DesktopHost.Instance, panel, cover: PanelOrchestrator.Cover);
            drawSettings = () =>
            {
                if (status.Length > 0) panel.Label(status);
                editor.Draw(panel);
            };
            scroll = Vector2.zero;
        }

        private static List<(string Name, string Label)> Fonts() =>
            AssetManager.discoveredFonts.Select((font, index) => (font.name, AssetManager.FontName(index))).ToList();

        internal static void Draw()
        {
            if (window != null && DesktopHost.Instance.Theme == preview) window.Draw(Render);
        }

        private static void Render(IPanelSurface panel)
        {
            using (panel.Row())
            {
                panel.Button("Save and apply", () => apply = true);
                panel.Hint("Save this theme and use it on the desktop.");
                panel.Button("Cancel", () => cancel = true);
                panel.Hint("Discard the preview and restore the previous theme.");
            }
            float height = Mathf.Clamp(UiScale.Height - WindowMargin, Panel.HeaderHeight, SettingsHeight);
            scroll = panel.ScrollArea(scroll, height, 32, drawSettings!);
        }

        private static void ReleaseWindow()
        {
            editor = null;
            drawSettings = null;
            window?.Dispose();
            window = null;
        }

        private static void EndPreview()
        {
            ReleaseWindow();
            Theme? discarded = preview;
            preview = null;
            Sync();
            discarded?.Dispose();
        }

        internal static void Close()
        {
            ReleaseWindow();
            DesktopHost.Instance.SetTheme(null);
            preview?.Dispose();
            preview = null;
            saved?.Dispose();
            saved = null;
        }
    }
}
