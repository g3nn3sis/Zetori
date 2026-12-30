// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;
using Zetori.Base.Config.Keys;
using Zetori.UI.Panels;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class SettingsPage : AppPage
    {
        private const float SettingHeight = 56, KeyHeight = 42, KeyRoom = 118, KeyCapHeight = 26;
        private const float SwatchWidth = 42, SwatchHeight = 28, AccentSize = 24, SwatchGap = 9;
        private static readonly AppPalette[] Palettes = (AppPalette[])Enum.GetValues(typeof(AppPalette));
        private static readonly AppAccent[] Accents = (AppAccent[])Enum.GetValues(typeof(AppAccent));
        private static readonly string[] InterfaceNames = { "Panels", "App" };
        private readonly AppForm look, mode, conflicts;
        private AppCanvas canvas = null!;

        internal SettingsPage(AppContext context) : base(context)
        {
            look = context.Make("Appearance", new AppPanel(context.Owner).DrawLook);
            mode = context.Make("Mode", MainPanel.DrawMode);
            conflicts = context.Make("Keys", KeybindPanel.DrawConflicts);
        }

        internal override void Actions(AppView view, List<AppAction> actions)
        {
            if (view == AppView.Keys) actions.Add(new AppAction("Reset Keys", () => canvas.Confirm("Reset Keys", "Every key goes back to its default. Undo in Interface brings your keys back.", KeyBinds.ResetAll)));
            else base.Actions(view, actions);
        }

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            canvas.Title(AppMap.Title(view), 2);
            switch (view)
            {
                case AppView.General:
                    canvas.Form(mode);
                    base.Draw(canvas, view);
                    break;
                case AppView.Appearance:
                    DrawInterface();
                    DrawPalette();
                    DrawAccent();
                    canvas.Form(look);
                    break;
                case AppView.Keys:
                    canvas.Form(conflicts);
                    foreach (KeyBind bind in KeyBinds.All) DrawKey(bind);
                    break;
                default:
                    base.Draw(canvas, view);
                    break;
            }
        }

        private Rect Setting(string title, string about)
        {
            Rect area = canvas.Take(SettingHeight);
            canvas.Pair(area, title, about);
            canvas.Window.Painter.DrawSolid(new Rect(area.x, area.yMax + canvas.Window.ItemGap / 2, area.width, canvas.Window.UnitsPerPixel), canvas.Theme.Edge);
            return area;
        }

        private void DrawInterface()
        {
            Rect area = Setting("Desktop UI", "Panels are separate windows. App is this one.");
            var control = new Rect(area.xMax - 190, area.center.y - canvas.Line / 2, 190, canvas.Line);
            if (canvas.Window.Segmented(control, 1, InterfaceNames) == 0) Context.Settings.Interface.Value = DesktopInterface.Panels;
        }

        private void DrawPalette()
        {
            Rect area = Setting("Surface", "The colour of the window.");
            float x = area.xMax - Palettes.Length * (SwatchWidth + SwatchGap) + SwatchGap;
            foreach (AppPalette palette in Palettes)
            {
                var swatch = new Rect(x, area.center.y - SwatchHeight / 2, SwatchWidth, SwatchHeight);
                if (Swatch(swatch, AppLooks.SurfaceOf(palette), 7, Context.Settings.Palette.Value == palette, palette.ToString())) Context.Settings.Palette.Value = palette;
                x += SwatchWidth + SwatchGap;
            }
        }

        private void DrawAccent()
        {
            AppSettings settings = Context.Settings;
            Rect area = Setting("Accent", "The logo, switches and sliders. The last one is your own colour.");
            float x = area.xMax - Accents.Length * (AccentSize + SwatchGap) + SwatchGap;
            foreach (AppAccent accent in Accents)
            {
                var swatch = new Rect(x, area.center.y - AccentSize / 2, AccentSize, AccentSize);
                if (Swatch(swatch, AppLooks.AccentOf(accent, settings), AccentSize / 2, settings.Accent.Value == accent, accent.ToString())) settings.Accent.Value = accent;
                x += AccentSize + SwatchGap;
            }
            if (settings.Accent.Value != AppAccent.Custom) return;
            Color picked = canvas.Window.ColorPicker(new Color(settings.AccentRed.Value, settings.AccentGreen.Value, settings.AccentBlue.Value));
            (settings.AccentRed.Value, settings.AccentGreen.Value, settings.AccentBlue.Value) = (picked.r, picked.g, picked.b);
        }

        private bool Swatch(Rect area, Color color, float radius, bool chosen, string name)
        {
            bool click = canvas.Window.Pressed(area);
            if (!canvas.Painting) return click;
            canvas.Window.Ring(area, color, Mathf.Max(area.width, area.height), radius);
            canvas.Window.Ring(area, new Color(1, 1, 1, 0.2f), canvas.Window.UnitsPerPixel, radius);
            if (chosen) canvas.Window.Ring(new Rect(area.x, area.y - 4, area.width + 8, area.height + 8), canvas.Theme.Text, 2, radius + 4);
            if (canvas.Window.Over(area)) canvas.Window.Tip = name;
            return click;
        }

        private void DrawKey(KeyBind bind)
        {
            Rect area = canvas.Take(KeyHeight);
            bool listening = KeyBinds.KeepListening(bind.Label);
            ConfigEntryBase entry = bind.Entry;
            canvas.Text(new Rect(area.x, area.y, area.width - KeyRoom, area.height), bind.Label);
            var cap = new Rect(area.xMax - KeyRoom, area.center.y - KeyCapHeight / 2, KeyRoom, KeyCapHeight);
            string key = listening ? "Press a key" : KeyNames.Of(bind.Entry.Value);
            if (canvas.Button(cap, key, listening)) KeyBinds.ToggleListening(bind.Label, pressed => bind.Entry.Value = pressed);
            canvas.Window.Painter.DrawSolid(new Rect(area.x, area.yMax + canvas.Window.ItemGap / 2, area.width, canvas.Window.UnitsPerPixel), canvas.Theme.Edge);
            if (canvas.Window.Over(area)) canvas.Window.Tip = entry.Description.Description;
        }
    }
}
