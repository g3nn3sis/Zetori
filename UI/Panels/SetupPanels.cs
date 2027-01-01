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
using Zetori.UI.Panels.Controls;
using UnityEngine;
using Zetori.UI.Desktop.Styling;
using UnityEngine.InputSystem;
using Zetori.UI.InGame;

namespace Zetori.UI.Panels
{
    internal sealed class SetupPanels
    {
        private const int PresetNameLength = 24;
        private const string NoDefaultPreset = "None";
        private const string PresetRowHelp = "Load this preset. Right click to rename it.";

        private readonly PanelOrchestrator owner;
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

        internal SetupPanels(PanelOrchestrator owner)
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

        internal void DrawPlayer(IPanelSurface panel)
        {
            DrawAppearance(panel);
            DrawWardrobeButton(panel);
            DrawMicrophone(panel);
            DrawTeleports(panel);
        }

        private void DrawWardrobeButton(IPanelSurface panel)
        {
            bool headset = panel is InGameSurface;
            bool open = !headset && PanelVisibility.IsShown(PanelId.Wardrobe);
            panel.Button(open ? "Close Wardrobe" : "Wardrobe", headset ? owner.Wardrobe.OpenHeadset : owner.ToggleWardrobe);
            panel.Hint("Open or close your cosmetics and outfit editor.");
        }

        internal static void DrawIdentity(IPanelSurface panel)
        {
            DrawAppearance(panel);
            DrawMicrophone(panel);
        }

        private static void DrawAppearance(IPanelSurface panel)
        {
            string playerName = panel.TextField(CasterConfig.PlayerName.Value, LocalPlayerManager.MaxNameLength, LocalPlayerManager.NormalizeName);
            CasterConfig.PlayerName.Value = playerName;
            panel.Hint(CasterConfig.PlayerName);
            panel.Button("Set Name", ApplyName, playerName.Length > 0);
            panel.Hint("Send the name to the game.");
            ColorControls.Draw(panel, CasterConfig.PlayerRed, CasterConfig.PlayerGreen, CasterConfig.PlayerBlue, "Your player colour. Drag on the wheel for the shade and along the bar for brightness, then Apply Color.");
            panel.Button("Apply Color", LocalPlayerManager.ChangeColor);
            panel.Hint("Send the colour to the game.");
        }

        private static void DrawMicrophone(IPanelSurface panel)
        {
            LocalPlayerManager.microphoneStatus = panel.Toggle("Microphone", LocalPlayerManager.microphoneStatus, "All Chat", "Push To Talk");
            panel.Hint(CasterConfig.Microphone);
        }

        private static void ApplyName() => LocalPlayerManager.ChangeName(CasterConfig.PlayerName.Value);

        internal static void DrawTeleports(IPanelSurface panel)
        {
            if (VrCameraRig.HeadsetActive) return;
            bool allowed = RigTeleport.Allowed;
            panel.Button("Be At Table", RigTeleport.ToTable, allowed);
            panel.Hint("Teleport (TP) your own player onto the table.");
            panel.Button("Be At Stump", RigTeleport.ToStump, allowed && LaunchSpawn.Captured);
            panel.Hint("Teleport (TP) your own player back to where you spawned when the game opened.");
            panel.Button(RigTeleport.SpectatedPlayer != null ? "Be At Player" : "Be At Camera", RigTeleport.ToView, allowed);
            panel.Hint("Teleport (TP) your own player to the player you are spectating, or to the camera when you aren't spectating anyone.");
        }

        internal static void DrawSettings(IPanelSurface panel)
        {
            DrawBehaviour(panel);
            if (panel.Fold("Performance")) panel.Indented(() => DrawPerformance(panel));
        }

        internal static void DrawBehaviour(IPanelSurface panel)
        {
            DrawListener(panel);
            DrawNewRigs(panel);
            DrawPrivacy(panel);
            DrawAfkKick(panel);
        }

        internal static void DrawListener(IPanelSurface panel)
        {
            CameraManager.audioListener = panel.Toggle("Audio Listener", CameraManager.audioListener);
            panel.Hint(CasterConfig.AudioListener);
        }

        internal static void DrawNewRigs(IPanelSurface panel)
        {
            if (!CasterConfig.AdvancedMode.Value) return;
            NetworkedPlayerManager.RegisterNewRigs = panel.Toggle("Register New Rigs", NetworkedPlayerManager.RegisterNewRigs);
            panel.Hint(CasterConfig.RegisterNewRigs);
        }

        internal static void DrawPrivacy(IPanelSurface panel)
        {
            CasterConfig.DiscordPresence.Value = panel.Toggle("Discord Presence", CasterConfig.DiscordPresence.Value);
            panel.Hint(CasterConfig.DiscordPresence);
            CasterConfig.HideRoomCodes.Value = panel.Toggle("Hide Room Codes", CasterConfig.HideRoomCodes.Value);
            panel.Hint(CasterConfig.HideRoomCodes);
        }

        internal static void DrawAfkKick(IPanelSurface panel)
        {
            CasterConfig.DisableAfkKick.Value = panel.Toggle("Disable AFK Kick", CasterConfig.DisableAfkKick.Value);
            panel.Hint(CasterConfig.DisableAfkKick);
        }

        internal static void DrawPerformance(IPanelSurface panel)
        {
            CasterConfig.DisableVSync.Value = panel.Toggle("Disable VSync", CasterConfig.DisableVSync.Value);
            panel.Hint(CasterConfig.DisableVSync);
            CasterConfig.UncapFps.Value = panel.Toggle("Uncap FPS", CasterConfig.UncapFps.Value);
            panel.Hint(CasterConfig.UncapFps);
        }

        internal void DrawUiControl(IPanelSurface panel)
        {
            bool desktop = panel is not InGameSurface;
            if (desktop) AppPanel.DrawSwitch(panel);
            DrawUiScale(panel);
            CasterConfig.SnapPanels.Value = panel.Toggle("Panel Snapping", CasterConfig.SnapPanels.Value);
            panel.Hint(CasterConfig.SnapPanels);
            if (desktop) InteractionSoundControls.Draw(panel);
            DrawGuidance(panel);
            CasterConfig.CompactPanels.Value = panel.Toggle("Compact Panels", CasterConfig.CompactPanels.Value);
            panel.Hint(CasterConfig.CompactPanels);
            CasterConfig.PanelOpacity.Value = panel.Slider("Panel Opacity", CasterConfig.PanelOpacity.Value, 0.2f, 1f, "P0");
            panel.Hint(CasterConfig.PanelOpacity);
            DrawAutoHide(panel);
            DrawUndo(panel);
            if (panel.Fold("Themes")) panel.Indented(() => DrawThemes(panel));
            if (!desktop) return;
            DesktopStyleControls.Draw(panel);
            DesktopWindowControls.Draw(panel);
        }

        internal static void DrawGuidance(IPanelSurface panel)
        {
            CasterConfig.HoverHelp.Value = panel.Toggle("Hover Help", CasterConfig.HoverHelp.Value);
            panel.Hint(CasterConfig.HoverHelp);
            CasterConfig.FeatureHints.Value = panel.Toggle("Feature Hints", CasterConfig.FeatureHints.Value);
            panel.Hint(CasterConfig.FeatureHints);
        }

        internal static void DrawAutoHide(IPanelSurface panel)
        {
            CasterConfig.AutoHidePanels.Value = panel.FoldToggle("Auto Hide", CasterConfig.AutoHidePanels.Value, out bool autoHideOpen);
            panel.Hint(CasterConfig.AutoHidePanels);
            if (autoHideOpen) panel.Indented(() => DrawAutoHideDelay(panel));
        }

        private static void DrawAutoHideDelay(IPanelSurface panel)
        {
            CasterConfig.AutoHideSeconds.Value = Mathf.Round(panel.Slider("Hide After", CasterConfig.AutoHideSeconds.Value, 1f, 30f, "F0", " s"));
            panel.Hint(CasterConfig.AutoHideSeconds);
        }

        private static void DrawUiScale(IPanelSurface panel)
        {
            panel.Label($"UI Scale: {UiScale.Multiplier:F2}x");
            using (panel.Row())
            {
                panel.Button("-", UiScale.Decrease, UiScale.CanDecrease);
                panel.Hint(CasterConfig.UiScale);
                panel.Button("+", UiScale.Increase, UiScale.CanIncrease);
                panel.Hint(CasterConfig.UiScale);
            }
        }

        private static void DrawUndo(IPanelSurface panel)
        {
            bool canUndo = SettingsHistory.CanUndo;
            panel.Button(canUndo ? $"Undo: {SettingsHistory.NextUndo}" : "Nothing To Undo", SettingsHistory.Undo, canUndo);
            panel.Hint($"Put back the last setting change. Ctrl+{KeyNames.Of(CasterConfig.UndoKey.Value)} does the same.");
            bool canRedo = SettingsHistory.CanRedo;
            panel.Button(canRedo ? $"Redo: {SettingsHistory.NextRedo}" : "Nothing To Redo", SettingsHistory.Redo, canRedo);
            panel.Hint($"Reapply the last undone change. Ctrl+Shift+{KeyNames.Of(CasterConfig.UndoKey.Value)} does the same.");
        }

        internal void DrawThemes(IPanelSurface panel)
        {
            panel.Label($"Current: {ColorSpace.Current.Name}");
            OptionButton.Draw(panel, ColorSpace.CustomName, ColorSpace.IsCustom, () => CasterConfig.Theme.Value = ColorSpace.CustomName);
            panel.Hint("Pick your own colour with the colour wheel that appears.");
            if (ColorSpace.IsCustom) customColors.Draw(panel);
            if (CasterConfig.Style.Style.Value != DesktopStyle.Zetori)
            {
                OptionButton.Draw(panel, ColorSpace.StyleName, ColorSpace.IsStyle, () => CasterConfig.Theme.Value = ColorSpace.StyleName);
                panel.Hint("Use the colours that come with the chosen style.");
            }
            gradient.Draw(panel);
            themeScroll = panel.ScrollArea(themeScroll, Panel.ListHeight, ColorSpace.Themes.Length, () =>
            {
                for (int i = 0; i < ColorSpace.Themes.Length; i++)
                {
                    panel.Button(ColorSpace.Themes[i].Name, themeButtons[i]);
                    panel.Hint("Use this colour theme.");
                }
            });
        }

        internal void DrawPresets(IPanelSurface panel)
        {
            if (presetsDirty || presetFolder.Changed()) RefreshPresets();
            DrawSaving(panel);
            DrawSavedPresets(panel);
        }

        internal void DrawSaving(IPanelSurface panel)
        {
            bool autoSave = panel.Toggle("Autosave", CasterConfig.AutoSave.Value);
            panel.Hint(CasterConfig.AutoSave);
            if (autoSave != CasterConfig.AutoSave.Value)
            {
                CasterConfig.AutoSave.Value = autoSave;
                CasterConfig.ForceSave();
            }
            panel.Button("Save Settings", CasterConfig.ForceSave);
            panel.Hint("Write the current settings to disk now.");
            panel.Button("Restore Defaults", () => panel.Confirm(AskRestoreDefaults()));
            panel.Hint("Put every setting back to the values Zetori ships with. Panel positions and saved presets are kept, and Undo brings your settings back.");
        }

        private void DrawSavedPresets(IPanelSurface panel)
        {
            presetName = panel.TextField(presetName, PresetNameLength, Presets.Sanitize);
            panel.Hint("Type a name for the preset to save.");
            panel.Button("Save Preset", () => ConfirmSavePreset(panel), PresetCatalog.IsPreset(presetName.Trim()));
            panel.Hint("Save every setting except ZFX and Skies under the name above, to load again later. Those two are saved in the Look Presets panel.");
            if (ImportControls.Draw(panel, Presets.Importer, "Import Preset", "Pick a .cfg preset, from Downloads by default, and move it into the Zetori Configs folder so it can be loaded.")) presetsDirty = true;

            if (presetNames.Length == 0)
            {
                panel.Label("No presets saved.");
                return;
            }
            if (panel.Fold("Defaults")) panel.Indented(() => DrawPresetDefaults(panel));
            presetScroll =panel.ScrollArea(presetScroll, Panel.ListHeight, presetNames.Length, () =>
            {
                for (int i = 0; i < presetNames.Length; i++)
                {
                    int index = i;
                    if (presetNames[index] == renaming)
                    {
                        DrawRenameRow(panel, presetNames[index]);
                        continue;
                    }
                    string name = presetNames[index];
                    using (panel.Row())
                    {
                        panel.Button(name, presetLoad[index], presetRename[index]);
                        panel.Hint(PresetRowHelp);
                        panel.Button("x", () => ConfirmDeletePreset(panel, name));
                        panel.Hint("Delete this preset.");
                    }
                }
            });
        }

        private void DrawPresetDefaults(IPanelSurface panel)
        {
            panel.Button($"Desktop Default: {DefaultPresetName(PresetPlatform.Desktop)}", nextDesktopDefault, previousDesktopDefault);
            panel.Hint("The preset loaded when the game starts without a headset. Right click to step back.");
            panel.Button($"VR Default: {DefaultPresetName(PresetPlatform.Vr)}", nextVrDefault, previousVrDefault);
            panel.Hint("The preset loaded when the game starts in a headset. Right click to step back.");
            for (int slot = 0; slot < PresetKeys.SlotCount; slot++) DrawPresetKey(panel, slot);
        }

        private void DrawPresetKey(IPanelSurface panel, int slot)
        {
            string id = PresetKeyId(slot);
            string key = KeyBinds.KeepListening(id) ? "Press a key" : KeyNames.Of(PresetKeys.KeyOf(slot));
            using (panel.Row())
            {
                panel.Button($"Key {slot + 1}: {PresetKeys.PresetOf(slot) ?? NoDefaultPreset}", presetKeyNext[slot], presetKeyPrevious[slot]);
                panel.Hint("The preset this key loads. Click to step through the presets, right click to step back.");
                panel.Button(key, presetKeyListen[slot], presetKeyClear[slot]);
                panel.Hint("Click, then press the key that loads this preset. Right click to clear it.");
            }
        }

        internal static string PresetKeyId(int slot) => $"preset-key-{slot}";

        private void StepPresetKey(int slot, int step) =>
            PresetKeys.SetPreset(slot, PresetCatalog.Step(presetNames, PresetKeys.PresetOf(slot), step));

        private static string DefaultPresetName(PresetPlatform platform) => PresetDefaults.Get(platform) ?? NoDefaultPreset;

        private void StepDefaultPreset(PresetPlatform platform, int step) =>
            PresetDefaults.Set(platform, PresetCatalog.Step(presetNames, PresetDefaults.Get(platform), step));

        private void DrawRenameRow(IPanelSurface panel, string name)
        {
            using (panel.Row())
            {
                renameText = panel.TextField(renameText, PresetNameLength, Presets.Sanitize);
                panel.Hint("Type a new name for this preset.");
                panel.Button("Save", () => CommitRename(name), PresetCatalog.IsPreset(renameText.Trim()));
                panel.Hint("Save the new preset name.");
                panel.Button("x", () => renaming = null);
                panel.Hint("Cancel renaming.");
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
            $"Every setting goes back to the value Zetori ships with. Panel positions and saved presets are kept, and {UndoHelp.Where} brings your settings back.", RestoreDefaults);

        private void RestoreDefaults()
        {
            CasterConfig.RestoreDefaults();
            owner.ReapplyFromConfig();
        }

        private void ConfirmSavePreset(IPanelSurface panel)
        {
            string name = presetName.Trim();
            panel.ConfirmIf(presetNames.Contains(name, StringComparer.OrdinalIgnoreCase), "Replace Preset",
                $"The preset \"{name}\" already exists and is replaced with your current settings. This can't be undone.", () => SavePreset(name));
        }

        private void SavePreset(string name)
        {
            if (Presets.Save(name)) presetsDirty = true;
        }

        private void ConfirmDeletePreset(IPanelSurface panel, string name) => panel.Confirm("Delete Preset",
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
