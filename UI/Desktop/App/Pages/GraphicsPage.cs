// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Previews;
using Zetori.SavedLooks;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Popups;
using Zetori.UI.Sections;
using Zetori.Zfx.Shaders;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class GraphicsPage : AppPage
    {
        private const int NameLength = 24;
        private const float PictureFoot = 12, HoldWidth = 136, PictureSide = 380;
        private const string SavedMark = "saved looks";
        private readonly PhotoStrip looks;
        private readonly AppForm shaders;
        private readonly EffectsView effects;
        private AppCanvas canvas = null!;
        private string lookName = string.Empty;

        internal GraphicsPage(AppContext context) : base(context)
        {
            shaders = context.Make("ZFX Shaders", ZfxShadersSection.DrawAdjustments, AppView.Shaders, SectionId.Zfx, FormFolds.Chips);
            effects = new EffectsView(context);
            looks = new PhotoStrip("Looks", DrawPreset);
        }

        internal override bool HasSide(AppView view) => view == AppView.Shaders;

        internal override float SideWidth(AppView view) => PictureSide;

        internal override bool ShowsScreen(AppView view) => HasSide(view);

        internal override void Seek(AppForm form) => effects.Seek(form);

        internal override void Tick() => effects.Tick();

        internal override void Rest() => effects.Rest();

        public override void Dispose() => effects.Dispose();

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            if (view == AppView.Effects)
            {
                canvas.Space(4);
                effects.Draw(canvas);
                return;
            }
            looks.Draw(canvas, ZfxPresets.All.Count, ChosenLook());
            canvas.Space(8);
            canvas.Form(shaders);
        }

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            canvas.Space(6);
            DrawCompare(canvas.Screen());
            DrawSaved();
        }

        private void DrawCompare(Rect line)
        {
            var hold = new Rect(line.xMax - HoldWidth - PictureFoot, line.yMax - canvas.Line - PictureFoot, HoldWidth, canvas.Line);
            bool enabled = GUI.enabled;
            GUI.enabled &= CasterConfig.Zfx.Enabled.Value;
            canvas.Plate(hold);
            if (canvas.Window.HoldButton(hold, "Hold To Compare")) ZfxController.Compare();
            if (canvas.Window.Over(hold)) canvas.Window.Tip = "Shows the game without ZFX while you hold it.";
            GUI.enabled = enabled;
        }

        private static int ChosenLook()
        {
            if (!CasterConfig.Zfx.Enabled.Value) return -1;
            for (int i = 0; i < ZfxPresets.All.Count; i++)
                if (ZfxPresets.All[i].Name == CasterConfig.Zfx.Preset.Value) return i;
            return -1;
        }

        private void DrawSaved()
        {
            string[] saved = LookPresets.Names;
            canvas.Heading("Your Looks");
            Rect line = canvas.Take(canvas.Line);
            string name = lookName.Trim();
            bool known = saved.Contains(name, StringComparer.OrdinalIgnoreCase), allowed = LookPresets.IsAllowed(name);
            string caption = known ? "Update" : "Save";
            bool save = canvas.ButtonFromRight(ref line, caption, enabled: allowed);
            lookName = Presets.Typed(canvas.Window.Field(line, lookName, NameLength, "Name this look", out bool entered));
            if (allowed && (save || entered)) Save(name, known);
            if (saved.Length == 0)
            {
                canvas.Note("Saves your ZFX and sky settings together, so you can bring them back with one click.");
                return;
            }
            canvas.Space(4);
            bool menu = Event.current.type == EventType.MouseDown && Event.current.button == 1;
            int picked = canvas.Chips(SavedMark, saved, -1, out int pointed);
            if (pointed < 0) return;
            canvas.Window.Tip = "Click to use this look. Right-click for more.";
            if (menu)
            {
                Event.current.Use();
                OpenLookMenu(saved[pointed]);
            }
            else if (picked >= 0 && LookPresets.Load(saved[picked])) lookName = saved[picked];
        }

        private void Save(string name, bool known)
        {
            canvas.Window.FinishTyping();
            if (!known) LookPresets.Save(name);
            else canvas.Confirm("Update Look", $"The saved look \"{name}\" is replaced with your current ZFX and sky settings. This can't be undone.", () => LookPresets.Save(name));
        }

        private void OpenLookMenu(string look)
        {
            string wanted = lookName.Trim();
            var entries = new List<MenuEntry>
            {
                new MenuEntry("Use", () => LookPresets.Load(look)),
                new MenuEntry("Update", () => Save(look, true))
            };
            if (wanted != look && LookPresets.IsAllowed(wanted)) entries.Add(new MenuEntry($"Rename To {wanted}", () => LookPresets.Rename(look, wanted)));
            entries.Add(MenuEntry.Separator());
            entries.Add(new MenuEntry("Delete...", () => canvas.Confirm("Delete Look", $"The look \"{look}\" is deleted for good. This can't be undone.", () => LookPresets.Delete(look))));
            canvas.Window.OpenMenu(entries);
        }

        private void DrawPreset(int index)
        {
            ZfxPreset preset = ZfxPresets.All[index];
            bool chosen = CasterConfig.Zfx.Enabled.Value && CasterConfig.Zfx.Preset.Value == preset.Name;
            if (looks.Cell(preset.Name, preset.Description, chosen, ForestPhotos.Of(preset).Whole)) PresetPicker.Use(preset);
        }
    }
}
