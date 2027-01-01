// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.Player;
using Zetori.Player.Local;
using Zetori.Player.Movement;
using Zetori.Shared;
using Zetori.UI.Sections.Controls;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Zetori.UI.Sections
{
    internal sealed class SetupSections
    {
        private const int PresetNameLength = 24;
        private const string NoDefaultPreset = "None";
        private const string PresetRowHelp = "Load this preset. Right click to rename it.";

        private readonly DesktopApp owner;
        private readonly DiskChangeCheck presetFolder = Presets.WatchFolder();
        private readonly GradientControls gradient = new GradientControls();
        private readonly CustomColorControls customColors = new CustomColorControls();
        private readonly Action[] themeButtons;
        private readonly Action nextDesktopDefault;
        private readonly Action previousDesktopDefault;
        private readonly Action nextVrDefault;
        private readonly Action previousVrDefault;
        private readonly Action[] presetKeyNext = new Action[PresetKeys.SlotCount];
        private readonly Action[] presetKeyPrevious = new Action[PresetKeys.SlotCount];
        private readonly Action[] presetKeyListen = new Action[PresetKeys.SlotCount];
        private readonly Action[] presetKeyClear = new Action[PresetKeys.SlotCount];
        private Vector2 themeScroll;
        private Vector2 presetScroll;
        private string presetName = string.Empty;
        private string[] presetNames = Array.Empty<string>();
        private Action[] presetLoad = Array.Empty<Action>();
        private Action[] presetRename = Array.Empty<Action>();
        private bool presetsDirty = true;
        private string? renaming;
        private string renameText = string.Empty;

        internal SetupSections(DesktopApp owner)
        {
            this.owner = owner;
            themeButtons = new Action[ColorSpace.Themes.Length];
            for (int i = 0; i < themeButtons.Length; i++)
            {
                int index = i;
                themeButtons[i] = () => owner.SetTheme(index);
            }
            nextDesktopDefault = () => StepDefaultPreset(PresetPlatform.Desktop, 1);
            previousDesktopDefault = () => StepDefaultPreset(PresetPlatform.Desktop, -1);
            nextVrDefault = () => StepDefaultPreset(PresetPlatform.Vr, 1);
            previousVrDefault = () => StepDefaultPreset(PresetPlatform.Vr, -1);
            for (int slot = 0; slot < PresetKeys.SlotCount; slot++)
            {
                int index = slot;
                presetKeyNext[slot] = () => StepPresetKey(index, 1);
                presetKeyPrevious[slot] = () => StepPresetKey(index, -1);
                presetKeyListen[slot] = () => KeyBinds.ToggleListening(PresetKeyId(index), key => PresetKeys.SetKey(index, key));
                presetKeyClear[slot] = () => PresetKeys.SetKey(index, Key.None);
            }
        }

        internal void DrawPlayer(IControlSurface surface)
        {
            DrawAppearance(surface);
            DrawWardrobeButton(surface);
            DrawMicrophone(surface);
            DrawTeleports(surface);
        }

        private void DrawWardrobeButton(IControlSurface surface)
        {
            surface.Button("Wardrobe", owner.Wardrobe.OpenHeadset);
            surface.Hint("Open your cosmetics and outfit editor.");
        }

        internal static void DrawIdentity(IControlSurface surface)
        {
            DrawAppearance(surface);
            DrawMicrophone(surface);
        }

        private static void DrawAppearance(IControlSurface surface)
        {
            string playerName = surface.TextField(CasterConfig.PlayerName.Value, LocalPlayerManager.MaxNameLength, LocalPlayerManager.NormalizeName);
            CasterConfig.PlayerName.Value = playerName;
            surface.Hint(CasterConfig.PlayerName);
            surface.Button("Set Name", ApplyName, playerName.Length > 0);
            surface.Hint("Send the name to the game.");
            ColorControls.Draw(surface, CasterConfig.PlayerRed, CasterConfig.PlayerGreen, CasterConfig.PlayerBlue, "Your player colour. Drag on the wheel for the shade and along the bar for brightness, then Apply Color.");
            surface.Button("Apply Color", LocalPlayerManager.ChangeColor);
            surface.Hint("Send the colour to the game.");
        }

        private static void DrawMicrophone(IControlSurface surface)
        {
            LocalPlayerManager.microphoneStatus = surface.Toggle("Microphone", LocalPlayerManager.microphoneStatus, "All Chat", "Push To Talk");
            surface.Hint(CasterConfig.Microphone);
        }

        private static void ApplyName() => LocalPlayerManager.ChangeName(CasterConfig.PlayerName.Value);

        internal static void DrawTeleports(IControlSurface surface)
        {
            if (VrCameraRig.HeadsetActive) return;
            bool allowed = RigTeleport.Allowed;
            surface.Button("Be At Table", RigTeleport.ToTable, allowed);
            surface.Hint("Teleport (TP) your own player onto the table.");
            surface.Button("Be At Stump", RigTeleport.ToStump, allowed && LaunchSpawn.Captured);
            surface.Hint("Teleport (TP) your own player back to where you spawned when the game opened.");
            surface.Button(RigTeleport.SpectatedPlayer != null ? "Be At Player" : "Be At Camera", RigTeleport.ToView, allowed);
            surface.Hint("Teleport (TP) your own player to the player you are spectating, or to the camera when you aren't spectating anyone.");
        }

        internal static void DrawSettings(IControlSurface surface)
        {
            DrawBehaviour(surface);
            if (surface.Fold("Performance")) surface.Indented(() => DrawPerformance(surface));
        }

        internal static void DrawBehaviour(IControlSurface surface)
        {
            DrawListener(surface);
            DrawNewRigs(surface);
            DrawPrivacy(surface);
            DrawAfkKick(surface);
        }

        internal static void DrawListener(IControlSurface surface)
        {
            CameraManager.audioListener = surface.Toggle("Audio Listener", CameraManager.audioListener);
            surface.Hint(CasterConfig.AudioListener);
        }

        internal static void DrawNewRigs(IControlSurface surface)
        {
            if (!CasterConfig.AdvancedMode.Value) return;
            NetworkedPlayerManager.RegisterNewRigs = surface.Toggle("Register New Rigs", NetworkedPlayerManager.RegisterNewRigs);
            surface.Hint(CasterConfig.RegisterNewRigs);
        }

        internal static void DrawPrivacy(IControlSurface surface)
        {
            CasterConfig.DiscordPresence.Value = surface.Toggle("Discord Presence", CasterConfig.DiscordPresence.Value);
            surface.Hint(CasterConfig.DiscordPresence);
            CasterConfig.HideRoomCodes.Value = surface.Toggle("Hide Room Codes", CasterConfig.HideRoomCodes.Value);
            surface.Hint(CasterConfig.HideRoomCodes);
        }

        internal static void DrawAfkKick(IControlSurface surface)
        {
            CasterConfig.DisableAfkKick.Value = surface.Toggle("Disable AFK Kick", CasterConfig.DisableAfkKick.Value);
            surface.Hint(CasterConfig.DisableAfkKick);
        }

        internal static void DrawPerformance(IControlSurface surface)
        {
            CasterConfig.DisableVSync.Value = surface.Toggle("Disable VSync", CasterConfig.DisableVSync.Value);
            surface.Hint(CasterConfig.DisableVSync);
            CasterConfig.UncapFps.Value = surface.Toggle("Uncap FPS", CasterConfig.UncapFps.Value);
            surface.Hint(CasterConfig.UncapFps);
        }

        internal void DrawUiControl(IControlSurface surface)
        {
            DrawUiScale(surface);
            DrawGuidance(surface);
            DrawAutoHide(surface);
            DrawUndo(surface);
            if (surface.Fold("Themes")) surface.Indented(() => DrawThemes(surface));
        }

        internal static void DrawGuidance(IControlSurface surface)
        {
            CasterConfig.HoverHelp.Value = surface.Toggle("Hover Help", CasterConfig.HoverHelp.Value);
            surface.Hint(CasterConfig.HoverHelp);
            CasterConfig.FeatureHints.Value = surface.Toggle("Feature Hints", CasterConfig.FeatureHints.Value);
            surface.Hint(CasterConfig.FeatureHints);
        }

        internal static void DrawAutoHide(IControlSurface surface)
        {
            CasterConfig.AutoHideApp.Value = surface.FoldToggle("Auto Hide", CasterConfig.AutoHideApp.Value, out bool autoHideOpen);
            surface.Hint(CasterConfig.AutoHideApp);
            if (autoHideOpen) surface.Indented(() => DrawAutoHideDelay(surface));
        }

        private static void DrawAutoHideDelay(IControlSurface surface)
        {
            CasterConfig.AutoHideSeconds.Value = Mathf.Round(surface.Slider("Hide After", CasterConfig.AutoHideSeconds.Value, 1f, 30f, "F0", " s"));
            surface.Hint(CasterConfig.AutoHideSeconds);
        }

        private static void DrawUiScale(IControlSurface surface)
        {
            surface.Label($"UI Scale: {UiScale.Multiplier:F2}x");
            using (surface.Row())
            {
                surface.Button("-", UiScale.Decrease, UiScale.CanDecrease);
                surface.Hint(CasterConfig.UiScale);
                surface.Button("+", UiScale.Increase, UiScale.CanIncrease);
                surface.Hint(CasterConfig.UiScale);
            }
        }

        private static void DrawUndo(IControlSurface surface)
        {
            bool canUndo = SettingsHistory.CanUndo;
            surface.Button(canUndo ? $"Undo: {SettingsHistory.NextUndo}" : "Nothing To Undo", SettingsHistory.Undo, canUndo);
            surface.Hint($"Put back the last setting change. Ctrl+{KeyNames.Of(CasterConfig.UndoKey.Value)} does the same.");
            bool canRedo = SettingsHistory.CanRedo;
            surface.Button(canRedo ? $"Redo: {SettingsHistory.NextRedo}" : "Nothing To Redo", SettingsHistory.Redo, canRedo);
            surface.Hint($"Reapply the last undone change. Ctrl+Shift+{KeyNames.Of(CasterConfig.UndoKey.Value)} does the same.");
        }

        internal void DrawThemes(IControlSurface surface)
        {
            surface.Label($"Current: {ColorSpace.Current.Name}");
            OptionButton.Draw(surface, ColorSpace.CustomName, ColorSpace.IsCustom, () => CasterConfig.Theme.Value = ColorSpace.CustomName);
            surface.Hint("Pick your own colour with the colour wheel that appears.");
            if (ColorSpace.IsCustom) customColors.Draw(surface);
            gradient.Draw(surface);
            themeScroll = surface.ScrollArea(themeScroll, DesktopSurface.ListHeight, ColorSpace.Themes.Length, () =>
            {
                for (int i = 0; i < ColorSpace.Themes.Length; i++)
                {
                    surface.Button(ColorSpace.Themes[i].Name, themeButtons[i]);
                    surface.Hint("Use this colour theme.");
                }
            });
        }

        internal void DrawPresets(IControlSurface surface)
        {
            if (presetsDirty || presetFolder.Changed()) RefreshPresets();
            DrawSaving(surface);
            DrawSavedPresets(surface);
        }

        internal void DrawSaving(IControlSurface surface)
        {
            bool autoSave = surface.Toggle("Autosave", CasterConfig.AutoSave.Value);
            surface.Hint(CasterConfig.AutoSave);
            if (autoSave != CasterConfig.AutoSave.Value)
            {
                CasterConfig.AutoSave.Value = autoSave;
                CasterConfig.ForceSave();
            }
            surface.Button("Save Settings", CasterConfig.ForceSave);
            surface.Hint("Write the current settings to disk now.");
            surface.Button("Restore Defaults", () => surface.Confirm(AskRestoreDefaults()));
            surface.Hint("Put every setting back to the values Zetori ships with. The window's place and saved presets are kept, and Undo brings your settings back.");
        }

        private void DrawSavedPresets(IControlSurface surface)
        {
            presetName = surface.TextField(presetName, PresetNameLength, Presets.Typed);
            surface.Hint("Type a name for the preset to save.");
            surface.Button("Save Preset", () => ConfirmSavePreset(surface), PresetCatalog.IsPreset(presetName.Trim()));
            surface.Hint("Save every setting except ZFX and Skies under the name above, to load again later. Those two are saved in Look Presets.");
            if (ImportControls.Draw(surface, Presets.Importer, "Import Preset", "Pick a .cfg preset, from Downloads by default, and move it into the Zetori Configs folder so it can be loaded.")) presetsDirty = true;

            if (presetNames.Length == 0)
            {
                surface.Label("No presets saved.");
                return;
            }
            if (surface.Fold("Defaults")) surface.Indented(() => DrawPresetDefaults(surface));
            presetScroll =surface.ScrollArea(presetScroll, DesktopSurface.ListHeight, presetNames.Length, () =>
            {
                for (int i = 0; i < presetNames.Length; i++)
                {
                    int index = i;
                    if (presetNames[index] == renaming)
                    {
                        DrawRenameRow(surface, presetNames[index]);
                        continue;
                    }
                    string name = presetNames[index];
                    using (surface.Row())
                    {
                        surface.Button(name, presetLoad[index], presetRename[index]);
                        surface.Hint(PresetRowHelp);
                        surface.Button("x", () => ConfirmDeletePreset(surface, name));
                        surface.Hint("Delete this preset.");
                    }
                }
            });
        }

        private void DrawPresetDefaults(IControlSurface surface)
        {
            surface.Button($"Desktop Default: {DefaultPresetName(PresetPlatform.Desktop)}", nextDesktopDefault, previousDesktopDefault);
            surface.Hint("The preset loaded when the game starts without a headset. Right click to step back.");
            surface.Button($"VR Default: {DefaultPresetName(PresetPlatform.Vr)}", nextVrDefault, previousVrDefault);
            surface.Hint("The preset loaded when the game starts in a headset. Right click to step back.");
            for (int slot = 0; slot < PresetKeys.SlotCount; slot++) DrawPresetKey(surface, slot);
        }

        private void DrawPresetKey(IControlSurface surface, int slot)
        {
            string id = PresetKeyId(slot);
            string key = KeyBinds.KeepListening(id) ? "Press a key" : KeyNames.Of(PresetKeys.KeyOf(slot));
            using (surface.Row())
            {
                surface.Button($"Key {slot + 1}: {PresetKeys.PresetOf(slot) ?? NoDefaultPreset}", presetKeyNext[slot], presetKeyPrevious[slot]);
                surface.Hint("The preset this key loads. Click to step through the presets, right click to step back.");
                surface.Button(key, presetKeyListen[slot], presetKeyClear[slot]);
                surface.Hint("Click, then press the key that loads this preset. Right click to clear it.");
            }
        }

        internal static string PresetKeyId(int slot) => $"preset-key-{slot}";

        private void StepPresetKey(int slot, int step) =>
            PresetKeys.SetPreset(slot, PresetCatalog.Step(presetNames, PresetKeys.PresetOf(slot), step));

        private static string DefaultPresetName(PresetPlatform platform) => PresetDefaults.Get(platform) ?? NoDefaultPreset;

        private void StepDefaultPreset(PresetPlatform platform, int step) =>
            PresetDefaults.Set(platform, PresetCatalog.Step(presetNames, PresetDefaults.Get(platform), step));

        private void DrawRenameRow(IControlSurface surface, string name)
        {
            using (surface.Row())
            {
                renameText = surface.TextField(renameText, PresetNameLength, Presets.Typed);
                surface.Hint("Type a new name for this preset.");
                surface.Button("Save", () => CommitRename(name), PresetCatalog.IsPreset(renameText.Trim()));
                surface.Hint("Save the new preset name.");
                surface.Button("x", () => renaming = null);
                surface.Hint("Cancel renaming.");
            }
        }

        private void BeginRename(string name)
        {
            renaming = name;
            renameText = name;
        }

        private void CommitRename(string name)
        {
            if (!Presets.Rename(name, renameText.Trim())) return;
            renaming = null;
            presetsDirty = true;
        }

        internal Confirmation AskRestoreDefaults() => new Confirmation("Restore Defaults",
            "Every setting goes back to the value Zetori ships with. The window's place and saved presets are kept, and Undo in Settings brings your settings back.", RestoreDefaults);

        private void RestoreDefaults()
        {
            CasterConfig.RestoreDefaults();
            owner.ReapplyFromConfig();
        }

        private void ConfirmSavePreset(IControlSurface surface)
        {
            string name = presetName.Trim();
            surface.ConfirmIf(presetNames.Contains(name, StringComparer.OrdinalIgnoreCase), "Replace Preset",
                $"The preset \"{name}\" already exists and is replaced with your current settings. This can't be undone.", () => SavePreset(name));
        }

        private void SavePreset(string name)
        {
            if (Presets.Save(name)) presetsDirty = true;
        }

        private void ConfirmDeletePreset(IControlSurface surface, string name) => surface.Confirm("Delete Preset",
            $"The preset \"{name}\" is deleted for good, along with any default or key that uses it. This can't be undone.", () => DeletePreset(name));

        private void DeletePreset(string name)
        {
            Presets.Delete(name);
            presetsDirty = true;
        }

        private void RefreshPresets()
        {
            presetsDirty = false;
            presetNames = Presets.Names();
            presetLoad = new Action[presetNames.Length];
            presetRename = new Action[presetNames.Length];
            for (int i = 0; i < presetNames.Length; i++)
            {
                string name = presetNames[i];
                presetLoad[i] = () => { if (Presets.Load(name)) owner.ReapplyFromConfig(); };
                presetRename[i] = () => BeginRename(name);
            }
        }
    }
}
