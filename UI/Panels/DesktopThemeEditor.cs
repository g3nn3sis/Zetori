// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using FluxUI.Styling;

namespace Zetori.UI.Panels
{
    internal static class DesktopThemeEditor
    {
        private static readonly int WindowId = Panel.NextWindowId();
        private static readonly GUI.WindowFunction RenderWindow = Render;
        private static readonly string SavedPath = Path.Combine(DataFolders.Configs, "DesktopTheme.xml");
        private static Theme? saved;
        private static Theme? preview;
        private static ThemeEditor? editor;
        private static Vector2 scroll;
        private static Rect bounds = new Rect(32f, 32f, 400f, 600f);
        private static bool bringToFront;
        private static string status = string.Empty;

        internal static bool Visible => editor != null;

        internal static void Sync()
        {
            if (CasterConfig.DesktopThemeEnabled.Value && saved == null)
            {
                try { saved = Theme.Load(SavedPath); }
                catch (Exception error)
                {
                    CasterConfig.DesktopThemeEnabled.Value = false;
                    Log.Exception(error, "Unable to load saved desktop theme");
                }
            }
            DesktopHost.Instance.SetTheme(preview ?? (CasterConfig.DesktopThemeEnabled.Value ? saved : null));
        }

        internal static void Open()
        {
            if (Visible) return;
            preview = new Theme
            {
                Accent = ColorSpace.Current.Color,
                FontSize = 11,
                Compact = CasterConfig.CompactPanels.Value,
                Opacity = CasterConfig.PanelOpacity.Value
            };
            status = string.Empty;
            if (File.Exists(SavedPath))
            {
                try { preview.Import(SavedPath); }
                catch (Exception error) { status = error.Message; }
            }
            editor = new ThemeEditor(preview, Path.Combine(DataFolders.Root, "Theme.xml"));
            KeyBinds.BeginTyping(editor);
            bringToFront = true;
        }

        internal static void Draw()
        {
            if (!Visible || DesktopHost.Instance.Theme != preview) return;
            bounds.width = Mathf.Min(400f, UiScale.Width);
            bounds.height = Mathf.Min(640f, UiScale.Height);
            bounds = GUILayout.Window(WindowId, UiScale.ClampToScreen(bounds), RenderWindow, "Desktop theme preview");
            if (bringToFront)
            {
                GUI.BringWindowToFront(WindowId);
                bringToFront = false;
            }
            if (Event.current.type == EventType.Repaint) PanelOrchestrator.Cover(bounds);
        }

        private static void Render(int id)
        {
            GUI.DragWindow(new Rect(0f, 0f, bounds.width, 20f));
            GUILayout.BeginHorizontal();
            bool apply = GUILayout.Button("Save and apply");
            bool cancel = GUILayout.Button("Cancel");
            GUILayout.EndHorizontal();
            if (status.Length > 0) GUILayout.Label(status);
            scroll = GUILayout.BeginScrollView(scroll);
            try { editor!.Draw(); }
            finally { GUILayout.EndScrollView(); }
            if (apply)
            {
                try { preview!.Save(SavedPath); }
                catch (Exception error)
                {
                    status = error.Message;
                    return;
                }
                saved?.Dispose();
                saved = preview;
                preview = null;
                CasterConfig.DesktopThemeEnabled.Value = true;
            }
            if (apply || cancel) EndPreview();
        }

        private static void EndPreview()
        {
            if (editor != null) KeyBinds.EndTyping(editor);
            editor = null;
            Theme? discarded = preview;
            preview = null;
            Sync();
            discarded?.Dispose();
        }

        internal static void Close()
        {
            if (editor != null) KeyBinds.EndTyping(editor);
            editor = null;
            DesktopHost.Instance.SetTheme(null);
            preview?.Dispose();
            preview = null;
            saved?.Dispose();
            saved = null;
        }
    }
}
