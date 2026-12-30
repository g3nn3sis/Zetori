// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.Player.Performance;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Panels;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class SettingsPage : AppPage
    {
        private const float InterfaceWidth = 190, ControlGap = 14;
        private const float SettingHeight = 56, KeyHeight = 34, KeyRoom = 118, KeyCapHeight = 26;
        private const float SwatchWidth = 42, SwatchHeight = 28, AccentSize = 24, SwatchGap = 11;
        private static readonly AppPalette[] Palettes = (AppPalette[])Enum.GetValues(typeof(AppPalette));
        private static readonly AppAccent[] Accents = (AppAccent[])Enum.GetValues(typeof(AppAccent));
        private static readonly string[] InterfaceNames = { "Panels", "App" };
        private static readonly KeyTopic[] LeftTopics = { KeyTopic.Zetori, KeyTopic.Players, KeyTopic.Picture, KeyTopic.Orbit, KeyTopic.Web };
        private static readonly KeyTopic[] RightTopics = { KeyTopic.Match, KeyTopic.Replays, KeyTopic.Flying, KeyTopic.Headset };
        private const string SurfaceMark = "surfaces", AccentMark = "accents";
        private const float SwatchRing = 4, BarsHeight = 120, StatHeight = 74;
        private readonly AppForm look, mode, menus, conflicts, saving, sounds, guidance, colors, speed;
        private readonly Action wheel, leftKeys, rightKeys;
        private readonly Action<int, Rect> drawStat, drawBar;
        private AppCanvas canvas = null!;
        private Rect bars;

        internal SettingsPage(AppContext context) : base(context)
        {
            look = context.Make("Appearance", context.Content.App.DrawLook, AppView.Appearance, PanelId.App);
            colors = context.Make("Headset Colors", context.Content.Setup.DrawThemes, AppView.Headset, PanelId.Theme);
            menus = context.Make("Headset Menus", ViewPanels.DrawPreview, AppView.Headset, PanelId.Wasd);
            mode = context.Make("Mode", MainPanel.DrawMode, AppView.General);
            saving = context.Make("Saving", context.Content.Setup.DrawSaving, AppView.General, PanelId.Presets);
            sounds = context.Make("Sounds", InteractionSoundControls.Draw, AppView.General);
            guidance = context.Make("Help", DrawGuidance, AppView.General);
            speed = context.Make("Frame Rate", SetupPanels.DrawPerformance, AppView.Performance, PanelId.Performance);
            conflicts = context.Make("Keys", KeybindPanel.DrawConflicts);
            AppSettings settings = context.Settings;
            AppForm custom = context.Make("Custom Accent", panel => ColorControls.Draw(panel, settings.AccentRed, settings.AccentGreen, settings.AccentBlue, "The accent colour. Drag on the wheel for the shade and along the bar for brightness."));
            wheel = () => canvas.Form(custom);
            leftKeys = () => DrawKeys(LeftTopics);
            rightKeys = () => DrawKeys(RightTopics);
            drawStat = DrawStat;
            drawBar = DrawBar;
        }

        internal override void Actions(AppView view, List<AppAction> actions)
        {
            bool undo = SettingsHistory.CanUndo, redo = SettingsHistory.CanRedo;
            if (redo) actions.Add(new AppAction("Redo", SettingsHistory.Redo));
            actions.Add(new AppAction("Undo", SettingsHistory.Undo, enabled: undo));
            if (view == AppView.Keys) actions.Add(new AppAction("Reset Keys", () => canvas.Confirm("Reset Keys", $"Every key goes back to its default. {UndoHelp.Where} brings your keys back.", KeyBinds.ResetAll)));
            else if (view == AppView.Performance) actions.Add(new AppAction("Measure Again", FrameMonitor.History.Reset));
            else base.Actions(view, actions);
        }

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            canvas.Title(AppMap.Title(view), 2);
            switch (view)
            {
                case AppView.General:
                    DrawInterface();
                    canvas.Form(mode);
                    canvas.Heading("Saving Your Settings");
                    canvas.Form(saving);
                    DrawHelp();
                    break;
                case AppView.Appearance:
                    DrawPalette();
                    DrawAccent();
                    canvas.Form(look);
                    break;
                case AppView.Headset:
                    canvas.Heading("Try The Headset Menus");
                    canvas.Form(menus);
                    canvas.Heading("Headset Colors");
                    canvas.Note("The colours of the headset menus, camera webs and the full screen overlay editor.");
                    canvas.Form(colors);
                    break;
                case AppView.Performance:
                    DrawPerformance();
                    break;
                case AppView.Keys:
                    canvas.Form(conflicts);
                    canvas.Columns(leftKeys, rightKeys);
                    break;
                default:
                    base.Draw(canvas, view);
                    break;
            }
        }

        private void DrawHelp()
        {
            canvas.Heading("Help And Sounds");
            canvas.Form(guidance);
            canvas.Form(sounds);
        }

        private static void DrawGuidance(IPanelSurface panel)
        {
            SetupPanels.DrawGuidance(panel);
            SetupPanels.DrawAutoHide(panel);
        }

        private void DrawPerformance()
        {
            canvas.Grid(4, 4, StatHeight, 10, drawStat);
            FrameHistory history = FrameMonitor.History;
            canvas.Heading("Last Ten Seconds");
            bars = canvas.Take(BarsHeight);
            canvas.Window.Painter.DrawTile(bars, 0, 0);
            for (int age = 0; age < history.Count; age++) drawBar(age, bars);
            canvas.Note("Milliseconds for one frame, averaged over each second. Shorter is faster.");
            canvas.Heading("Frame Rate");
            canvas.Form(speed);
        }

        private void DrawStat(int index, Rect area)
        {
            FrameHistory history = FrameMonitor.History;
            bool known = history.Count > 0;
            canvas.Window.Painter.DrawTile(area, 0, 0);
            (string value, string name) = index switch
            {
                0 => (known ? $"{1000f / history.MeanMs(0):F0}" : "-", "FPS"),
                1 => (known ? $"{history.LowFps:F0}" : "-", "1% low"),
                2 => (known ? $"{DisplayFormat.Decimal(history.PeakMs)} ms" : "-", "Longest frame"),
                _ => (known ? history.Spikes.ToString() : "-", "Spikes")
            };
            canvas.Text(new Rect(area.x + 14, area.y + 10, area.width - 20, 30), value, bold: true, growth: 9);
            canvas.Text(new Rect(area.x + 14, area.y + 42, area.width - 20, 18), name, opacity: 0.6f, growth: -1);
        }

        private void DrawBar(int age, Rect area)
        {
            FrameHistory history = FrameMonitor.History;
            float longest = 0.01f;
            for (int i = 0; i < history.Count; i++) longest = Mathf.Max(longest, history.MeanMs(i));
            float slot = (area.width - 28) / FrameHistory.Capacity, height = (area.height - 44) * history.MeanMs(age) / longest;
            float x = area.xMax - 14 - slot * (age + 1);
            canvas.Window.Painter.DrawBead(new Rect(x + slot * 0.2f, area.yMax - 12 - height, slot * 0.6f, height), PanelSkin.WithAlpha(canvas.Theme.Accent, age == 0 ? 1 : 0.6f));
            canvas.Centred(new Rect(x, area.yMax - 32 - height, slot, 18), DisplayFormat.Decimal(history.MeanMs(age)), growth: -2, opacity: 0.7f);
        }

        private Rect Setting(string title, string about, float controls)
        {
            Rect area = canvas.Take(SettingHeight);
            canvas.Pair(new Rect(area.x, area.y, area.width - controls - ControlGap, area.height), title, about);
            canvas.Window.Painter.DrawSolid(new Rect(area.x, area.yMax + canvas.Window.ItemGap / 2, area.width, canvas.Window.UnitsPerPixel), canvas.Theme.Edge);
            return area;
        }

        private void DrawInterface()
        {
            Rect area = Setting("Desktop UI", "Panels are separate windows. App is this one.", InterfaceWidth);
            var control = new Rect(area.xMax - InterfaceWidth, area.center.y - canvas.Line / 2, InterfaceWidth, canvas.Line);
            if (canvas.Window.Segmented(control, 1, InterfaceNames) == 0) Context.Settings.Interface.Value = DesktopInterface.Panels;
        }

        private void DrawPalette()
        {
            float room = SwatchRing + Palettes.Length * (SwatchWidth + SwatchGap) - SwatchGap;
            Rect area = Setting("Surface", "The colour of the window.", room);
            float x = area.xMax - room;
            foreach (AppPalette palette in Palettes)
            {
                var swatch = new Rect(x, area.center.y - SwatchHeight / 2, SwatchWidth, SwatchHeight);
                bool chosen = Context.Settings.Palette.Value == palette;
                if (Swatch(swatch, AppLooks.SurfaceOf(palette), 7, chosen, palette.ToString(), SurfaceMark, (int)palette)) Context.Settings.Palette.Value = palette;
                x += SwatchWidth + SwatchGap;
            }
            canvas.Mark(SurfaceMark, MarkStyle.Ring, 7 + SwatchRing);
        }

        private void DrawAccent()
        {
            AppSettings settings = Context.Settings;
            float room = SwatchRing + Accents.Length * (AccentSize + SwatchGap) - SwatchGap;
            Rect area = Setting("Accent", "The logo, switches and sliders. The last is your own.", room);
            float x = area.xMax - room;
            foreach (AppAccent accent in Accents)
            {
                var swatch = new Rect(x, area.center.y - AccentSize / 2, AccentSize, AccentSize);
                if (Swatch(swatch, AppLooks.AccentOf(accent, settings), AccentSize / 2, settings.Accent.Value == accent, accent.ToString(), AccentMark, (int)accent)) settings.Accent.Value = accent;
                x += AccentSize + SwatchGap;
            }
            canvas.Mark(AccentMark, MarkStyle.Ring, AccentSize / 2 + SwatchRing);
            canvas.Reveal("wheel", settings.Accent.Value == AppAccent.Custom, wheel);
        }

        private bool Swatch(Rect area, Color color, float radius, bool chosen, string name, string group, int key)
        {
            bool click = canvas.Window.Pressed(area);
            if (!canvas.Painting) return click;
            canvas.Window.Ring(area, color, Mathf.Max(area.width, area.height), radius);
            canvas.Window.Ring(area, new Color(1, 1, 1, 0.2f), canvas.Window.UnitsPerPixel, radius);
            if (chosen) canvas.Window.AimMark(group, key, canvas.Window.Around(area, SwatchRing));
            if (canvas.Window.Over(area)) canvas.Window.Tip = name;
            return click;
        }

        private void DrawKeys(KeyTopic[] topics)
        {
            foreach (KeyTopic topic in topics)
            {
                canvas.Heading(Describe(topic));
                foreach (KeyBind bind in KeyBinds.All)
                    if (bind.Topic == topic) DrawKey(bind);
            }
        }

        private static string Describe(KeyTopic topic) => topic switch
        {
            KeyTopic.Players => "Players And Voice",
            KeyTopic.Picture => "Framing",
            KeyTopic.Headset => "Headset Menus",
            KeyTopic.Orbit => "Spectator Camera",
            KeyTopic.Web => "Camera Web",
            KeyTopic.Match => "Match",
            _ => topic.ToString()
        };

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
