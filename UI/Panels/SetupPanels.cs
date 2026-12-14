// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.Player;
using Zetori.Player.Exaggeration;
using Zetori.Player.Local;
using Zetori.Player.Movement;
using Zetori.Replay;
using Zetori.UI.InGame;
using Zetori.UI.Panels.Controls;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Zetori.UI.Panels
{
    internal sealed class SetupPanels
    {
        private const int PresetNameLength = 24;
        private const string NoDefaultPreset = "None";
        private const string PresetRowHelp = "Load this preset. Right click to rename it.";

        private readonly PanelOrchestrator owner;
        private readonly GradientControls gradient = new GradientControls();
        private readonly CustomColorControls customColors = new CustomColorControls();
        private readonly Action[] themeButtons;
        private readonly Action<IPanelSurface> drawPlayerIdentity;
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
        private Action[] presetDelete = Array.Empty<Action>();
        private Action[] presetRename = Array.Empty<Action>();
        private bool presetsDirty = true;
        private string? renaming;
        private string renameText = string.Empty;

        internal SetupPanels(PanelOrchestrator owner)
        {
            this.owner = owner;
            drawPlayerIdentity = DrawPlayerIdentity;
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
            if (panel is InGameSurface && owner.Wardrobe.InHeadset)
            {
                owner.Wardrobe.Draw(panel, drawPlayerIdentity);
                return;
            }
            DrawPlayerIdentity(panel);
            DrawTeleports(panel);
        }

        private void DrawPlayerIdentity(IPanelSurface panel)
        {
            DrawAppearance(panel);
            DrawWardrobeButton(panel);
            DrawMicrophone(panel);
        }

        private void DrawWardrobeButton(IPanelSurface panel)
        {
            bool headset = panel is InGameSurface;
            bool open = headset ? owner.Wardrobe.InHeadset : PanelVisibility.IsShown(PanelId.Wardrobe);
            panel.Button(open ? "Close Wardrobe" : "Wardrobe", headset ? owner.Wardrobe.ToggleHeadset : owner.ToggleWardrobe);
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

        private static void DrawTeleports(IPanelSurface panel)
        {
            if (VrCameraRig.HeadsetActive) return;
            bool allowed = RigTeleport.Allowed;
            panel.Button("Be At Table", RigTeleport.ToTable, allowed);
            panel.Hint("Move your own player onto the table. Not in VR.");
            panel.Button("Be At Stump", RigTeleport.ToStump, allowed && LaunchSpawn.Captured);
            panel.Hint("Move your own player back to where you spawned when the game opened. Not in VR.");
            panel.Button(RigTeleport.SpectatedPlayer != null ? "Be At Player" : "Be At Camera", RigTeleport.ToView, allowed);
            panel.Hint("Move your own player to the player you are spectating, or to the camera when you aren't spectating anyone. Not in VR.");
        }

        internal static void DrawSettings(IPanelSurface panel)
        {
            CameraManager.audioListener = panel.Toggle("Audio Listener", CameraManager.audioListener);
            panel.Hint(CasterConfig.AudioListener);
            NetworkedPlayerManager.registerNewRigs = panel.Toggle("Register New Rigs", NetworkedPlayerManager.registerNewRigs);
            panel.Hint(CasterConfig.RegisterNewRigs);
            CasterConfig.DiscordPresence.Value = panel.Toggle("Discord Presence", CasterConfig.DiscordPresence.Value);
            panel.Hint(CasterConfig.DiscordPresence);
            CasterConfig.HideRoomCodes.Value = panel.Toggle("Hide Room Codes", CasterConfig.HideRoomCodes.Value);
            panel.Hint(CasterConfig.HideRoomCodes);
            CasterConfig.DisableAfkKick.Value = panel.Toggle("Disable AFK Kick", CasterConfig.DisableAfkKick.Value);
            panel.Hint(CasterConfig.DisableAfkKick);
            if (panel.Fold("Performance")) panel.Indented(() => DrawPerformance(panel));
            DrawRigExaggeration(panel);
        }

        private static void DrawPerformance(IPanelSurface panel)
        {
            CasterConfig.DisableVSync.Value = panel.Toggle("Disable VSync", CasterConfig.DisableVSync.Value);
            panel.Hint(CasterConfig.DisableVSync);
            CasterConfig.UncapFps.Value = panel.Toggle("Uncap FPS", CasterConfig.UncapFps.Value);
            panel.Hint(CasterConfig.UncapFps);
            NetworkedPlayerManager.bodyLerping = panel.Slider("Rig Interpolation", NetworkedPlayerManager.bodyLerping, 0.1f, 2.5f, "F2", "x");
            panel.Hint(CasterConfig.BodyLerping);
        }

        private static void DrawRigExaggeration(IPanelSurface panel)
        {
            ArmExaggeration.Enabled = panel.FoldToggle("Rig Exaggeration", ArmExaggeration.Enabled, out bool open);
            panel.Hint(CasterConfig.RigExaggeration);
            if (open) panel.Indented(() => DrawArmMovement(panel));
            if (ArmExaggeration.Enabled && ReplaySession.IsCapturing) panel.Label("Paused while recording or keeping an instant replay");
        }

        private static void DrawArmMovement(IPanelSurface panel)
        {
            ArmExaggeration.Amount = panel.Slider("Arm Movement", ArmExaggeration.Amount, ArmExaggeration.MinimumAmount, ArmExaggeration.MaximumAmount, "F2", "x");
            panel.Hint(CasterConfig.RigExaggerationAmount);
        }

        internal void DrawUiControl(IPanelSurface panel)
        {
            DrawUiScale(panel);
            CasterConfig.SnapPanels.Value = panel.Toggle("Panel Snapping", CasterConfig.SnapPanels.Value);
            panel.Hint(CasterConfig.SnapPanels);
            CasterConfig.HoverHelp.Value = panel.Toggle("Hover Help", CasterConfig.HoverHelp.Value);
            panel.Hint(CasterConfig.HoverHelp);
            CasterConfig.FeatureHints.Value = panel.Toggle("Feature Hints", CasterConfig.FeatureHints.Value);
            panel.Hint(CasterConfig.FeatureHints);
            CasterConfig.CompactPanels.Value = panel.Toggle("Compact Panels", CasterConfig.CompactPanels.Value);
            panel.Hint(CasterConfig.CompactPanels);
            CasterConfig.PanelOpacity.Value = panel.Slider("Panel Opacity", CasterConfig.PanelOpacity.Value, 0.2f, 1f, "P0");
            panel.Hint(CasterConfig.PanelOpacity);
            CasterConfig.AutoHidePanels.Value = panel.FoldToggle("Auto Hide", CasterConfig.AutoHidePanels.Value, out bool autoHideOpen);
            panel.Hint(CasterConfig.AutoHidePanels);
            if (autoHideOpen) panel.Indented(() => DrawAutoHideDelay(panel));
            DrawUndo(panel);
            if (panel.Fold("Themes")) panel.Indented(() => DrawThemes(panel));
        }

        private static void DrawAutoHideDelay(IPanelSurface panel)
        {
            CasterConfig.AutoHideSeconds.Value = Mathf.Round(panel.Slider("Hide After", CasterConfig.AutoHideSeconds.Value, 1f, 30f, "F0", " s"));
            panel.Hint(CasterConfig.AutoHideSeconds);
        }

        private static void DrawUiScale(IPanelSurface panel)
        {
            panel.Label($"UI Scale: {UiScale.Multiplier:F2}x");
            panel.HorizontalArea(() =>
            {
                panel.Button("-", UiScale.Decrease, UiScale.CanDecrease);
                panel.Hint(CasterConfig.UiScale);
                panel.Button("+", UiScale.Increase, UiScale.CanIncrease);
                panel.Hint(CasterConfig.UiScale);
            });
        }

        private static void DrawUndo(IPanelSurface panel)
        {
            bool canUndo = SettingsHistory.CanUndo;
            panel.Button(canUndo ? $"Undo: {SettingsHistory.NextUndo}" : "Nothing To Undo", SettingsHistory.Undo, canUndo);
            panel.Hint($"Put back the last setting change. Ctrl+{KeyNames.Of(CasterConfig.UndoKey.Value)} does the same.");
        }

        private void DrawThemes(IPanelSurface panel)
        {
            panel.Label($"Current: {ColorSpace.Current.Name}");
            panel.Button(ColorSpace.CustomName, () => CasterConfig.Theme.Value = ColorSpace.CustomName, !ColorSpace.IsCustom);
            panel.Hint("Pick your own colour with the colour wheel that appears.");
            if (ColorSpace.IsCustom) customColors.Draw(panel);
            gradient.Draw(panel);
            themeScroll = panel.ScrollArea(themeScroll, Panel.ListHeight, ColorSpace.Themes.Length, () =>
            {
                for (int i = 0; i < ColorSpace.Themes.Length; i++)
                {
                    panel.Button(ColorSpace.Themes[i].Name, themeButtons[i]);
                    panel.Hint("Use this colour theme for the panels.");
                }
            });
        }

        internal void DrawPresets(IPanelSurface panel)
        {
            if (presetsDirty || Presets.ChangedOnDisk()) RefreshPresets();

            bool autoSave = panel.Toggle("Autosave", CasterConfig.AutoSave.Value);
            panel.Hint(CasterConfig.AutoSave);
            if (autoSave != CasterConfig.AutoSave.Value)
            {
                CasterConfig.AutoSave.Value = autoSave;
                CasterConfig.ForceSave();
            }
            panel.Button("Save Settings", CasterConfig.ForceSave);
            panel.Hint("Write the current settings to disk now.");
            panel.Button("Restore Defaults", RestoreDefaults);
            panel.Hint("Put every setting back to the values Zetori ships with. Panel positions and saved presets are kept, and Undo brings your settings back.");

            presetName = panel.TextField(presetName, PresetNameLength, Presets.Sanitize);
            panel.Hint("Type a name for the preset to save.");
            panel.Button("Save Preset", SaveCurrentPreset, presetName.Trim().Length > 0 && !Presets.IsReserved(presetName.Trim()));
            panel.Hint("Save every setting under the name above, to load again later.");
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
                    panel.HorizontalArea(() =>
                    {
                        panel.Button(presetNames[index], presetLoad[index], presetRename[index]);
                        panel.Hint(PresetRowHelp);
                        panel.Button("x", presetDelete[index]);
                        panel.Hint("Delete this preset.");
                    });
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
            string key = KeyBinds.IsListening(id) ? "Press a key" : KeyNames.Of(PresetKeys.KeyOf(slot));
            panel.HorizontalArea(() =>
            {
                panel.Button($"Key {slot + 1}: {PresetKeys.PresetOf(slot) ?? NoDefaultPreset}", presetKeyNext[slot], presetKeyPrevious[slot]);
                panel.Hint("The preset this key loads. Click to step through the presets, right click to step back.");
                panel.Button(key, presetKeyListen[slot], presetKeyClear[slot]);
                panel.Hint("Click, then press the key that loads this preset. Right click to clear it.");
            });
        }

        private static string PresetKeyId(int slot) => $"preset-key-{slot}";

        private void StepPresetKey(int slot, int step)
        {
            string? current = PresetKeys.PresetOf(slot);
            int index = current == null ? -1 : Array.FindIndex(presetNames, name => string.Equals(name, current, StringComparison.OrdinalIgnoreCase));
            int choices = presetNames.Length + 1;
            int next = (index + 1 + step + choices) % choices - 1;
            PresetKeys.SetPreset(slot, next < 0 ? null : presetNames[next]);
        }

        private static string DefaultPresetName(PresetPlatform platform) => PresetDefaults.Get(platform) ?? NoDefaultPreset;

        private void StepDefaultPreset(PresetPlatform platform, int step)
        {
            string? current = PresetDefaults.Get(platform);
            int index = current == null ? -1 : Array.FindIndex(presetNames, name => string.Equals(name, current, StringComparison.OrdinalIgnoreCase));
            int choices = presetNames.Length + 1;
            int next = (index + 1 + step + choices) % choices - 1;
            PresetDefaults.Set(platform, next < 0 ? null : presetNames[next]);
        }

        private void DrawRenameRow(IPanelSurface panel, string name)
        {
            panel.HorizontalArea(() =>
            {
                renameText = panel.TextField(renameText, PresetNameLength, Presets.Sanitize);
                panel.Hint("Type a new name for this preset.");
                panel.Button("Save", () => CommitRename(name), renameText.Trim().Length > 0 && !Presets.IsReserved(renameText.Trim()));
                panel.Hint("Save the new preset name.");
                panel.Button("x", () => renaming = null);
                panel.Hint("Cancel renaming.");
            });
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

        private void RestoreDefaults()
        {
            CasterConfig.RestoreDefaults();
            owner.ReapplyFromConfig();
        }

        private void SaveCurrentPreset()
        {
            if (Presets.Save(presetName)) presetsDirty = true;
        }

        private void RefreshPresets()
        {
            presetsDirty = false;
            presetNames = Presets.Names();
            presetLoad = new Action[presetNames.Length];
            presetDelete = new Action[presetNames.Length];
            presetRename = new Action[presetNames.Length];
            for (int i = 0; i < presetNames.Length; i++)
            {
                string name = presetNames[i];
                presetLoad[i] = () => { if (Presets.Load(name)) owner.ReapplyFromConfig(); };
                presetDelete[i] = () => { Presets.Delete(name); presetsDirty = true; };
                presetRename[i] = () => BeginRename(name);
            }
        }
    }
}
