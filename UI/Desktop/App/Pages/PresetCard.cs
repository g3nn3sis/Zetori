// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.UI.Panels;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class PresetCard
    {
        private const int NameLength = 24, NoSlot = -1;
        private const float SwitchRoom = 46, KeyRoom = 118, RowHeight = 46;
        private readonly AppContext context;
        private readonly Action changed, drawRename;
        private AppCanvas canvas = null!;
        private string name = string.Empty, when = string.Empty;

        internal PresetCard(AppContext context, Action changed)
        {
            this.context = context;
            this.changed = changed;
            drawRename = () =>
            {
                if (canvas.Button(canvas.Take(canvas.Line + 2), "Rename", true)) Rename();
            };
        }

        internal string? Shown { get; private set; }

        internal void Show(string? preset, string savedAt)
        {
            if (preset != Shown) name = preset ?? string.Empty;
            (Shown, when) = (preset, savedAt);
        }

        internal void Load(string preset)
        {
            if (Presets.Load(preset)) context.Owner.ReapplyFromConfig();
        }

        internal string Describe(string preset)
        {
            bool desktop = Starts(PresetPlatform.Desktop, preset), headset = Starts(PresetPlatform.Vr, preset);
            string? key = KeyName(SlotOf(preset));
            string starts = desktop && headset ? "Loads at startup" : desktop ? "Loads on desktop" : headset ? "Loads in a headset" : string.Empty;
            if (key == null) return starts.Length > 0 ? starts : "Loads when you pick it";
            return starts.Length > 0 ? $"{starts}, key {key}" : $"Key {key}";
        }

        internal void AskReplace(AppCanvas shared, string preset) => shared.Confirm("Replace Preset",
            $"The preset \"{preset}\" is replaced with your current settings. This can't be undone.", () =>
            {
                if (Presets.Save(preset)) changed();
            });

        internal void Draw(AppCanvas shared)
        {
            canvas = shared;
            if (Shown is not { } preset) return;
            canvas.Space(6);
            canvas.Title(preset, 6);
            if (when.Length > 0) canvas.Note($"Saved {when}");
            canvas.Space(4);
            if (canvas.Button(canvas.Take(canvas.Line + 4), "Load", true)) Load(preset);
            if (canvas.Button(canvas.Take(canvas.Line), "Update To How It Is Now")) AskReplace(canvas, preset);
            canvas.Heading("Load By Itself");
            DrawDefault(PresetPlatform.Desktop, preset, "On Desktop", "Each time the game starts.");
            DrawDefault(PresetPlatform.Vr, preset, "In A Headset", "Each time you start in VR.");
            canvas.Heading("Shortcut");
            DrawShortcut(preset);
            canvas.Heading("Name");
            name = Presets.Sanitize(canvas.Window.Field(canvas.Take(canvas.Line), name, NameLength, "Name this preset", out bool entered));
            if (entered) Rename();
            canvas.Reveal("rename preset", CanRename, drawRename);
            canvas.Space(10);
            if (canvas.Button(canvas.Take(canvas.Line), "Delete Preset...")) AskDelete(preset);
        }

        private bool CanRename => Shown != null && name.Trim() != Shown && PresetCatalog.IsPreset(name.Trim());

        private void Rename()
        {
            if (!CanRename) return;
            string wanted = name.Trim();
            canvas.Window.FinishTyping();
            if (!Presets.Rename(Shown!, wanted)) return;
            (Shown, name) = (wanted, wanted);
            changed();
        }

        private void AskDelete(string preset) => canvas.Confirm("Delete Preset",
            $"The preset \"{preset}\" is deleted for good, along with any default or key that uses it. This can't be undone.", () =>
            {
                Presets.Delete(preset);
                changed();
            });

        private void DrawDefault(PresetPlatform platform, string preset, string title, string about)
        {
            Rect row = canvas.Take(RowHeight);
            bool starts = Starts(platform, preset);
            canvas.Pair(new Rect(row.x, row.y, row.width - SwitchRoom, row.height), title, about);
            bool wanted = canvas.Window.Switch(new Rect(row.xMax - SwitchRoom, row.y, SwitchRoom, row.height), starts);
            if (wanted != starts) PresetDefaults.Set(platform, wanted ? preset : null);
        }

        private void DrawShortcut(string preset)
        {
            int slot = SlotOf(preset);
            bool used = slot != NoSlot, listening = used && KeyBinds.KeepListening(SetupPanels.PresetKeyId(slot));
            int free = used ? slot : FreeSlot();
            Rect row = canvas.Take(RowHeight);
            canvas.Pair(new Rect(row.x, row.y, row.width - KeyRoom - 8, row.height), "Key", free == NoSlot ? "All preset keys are taken." : "Loads it at any time.");
            var button = new Rect(row.xMax - KeyRoom, row.center.y - canvas.Line / 2, KeyRoom, canvas.Line);
            if (canvas.Button(button, listening ? "Press a key" : KeyName(slot) ?? "Set Key", listening, free != NoSlot))
            {
                if (!used)
                {
                    PresetKeys.SetKey(free, Key.None);
                    PresetKeys.SetPreset(free, preset);
                }
                KeyBinds.ToggleListening(SetupPanels.PresetKeyId(free), key => PresetKeys.SetKey(free, key));
            }
            if (KeyName(slot) == null || !canvas.Button(canvas.Take(canvas.Line), "Remove Key")) return;
            PresetKeys.SetKey(slot, Key.None);
            PresetKeys.SetPreset(slot, null);
        }

        private static bool Starts(PresetPlatform platform, string preset) => string.Equals(PresetDefaults.Get(platform), preset, StringComparison.OrdinalIgnoreCase);

        private static string? KeyName(int slot) => slot == NoSlot || PresetKeys.KeyOf(slot) == Key.None ? null : KeyNames.Of(PresetKeys.KeyOf(slot));

        private static int SlotOf(string preset)
        {
            for (int slot = 0; slot < PresetKeys.SlotCount; slot++)
                if (string.Equals(PresetKeys.PresetOf(slot), preset, StringComparison.OrdinalIgnoreCase)) return slot;
            return NoSlot;
        }

        private static int FreeSlot()
        {
            for (int slot = 0; slot < PresetKeys.SlotCount; slot++)
                if (PresetKeys.PresetOf(slot) == null) return slot;
            return NoSlot;
        }
    }
}
