// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.Player;
using Zetori.Player.Exaggeration;
using Zetori.Replay;
using UnityEngine;

namespace Zetori.UI.Panels
{
    internal sealed class SetupPanels
    {
        private const int PresetNameLength = 24;
        private const string NoDefaultPreset = "None";
        private const string PresetRowHelp = "Load this preset. Right click to rename it.";

        private readonly PanelOrchestrator owner;
        private readonly Action[] themeButtons;
        private readonly Action nextDesktopDefault;
        private readonly Action previousDesktopDefault;
        private readonly Action nextVrDefault;
        private readonly Action previousVrDefault;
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
        }

        internal static void DrawPlayer(IPanelSurface panel)
        {
            string playerName = panel.TextField(CasterConfig.PlayerName.Value, LocalPlayerManager.MaxNameLength, LocalPlayerManager.NormalizeName);
            CasterConfig.PlayerName.Value = playerName;
            float cooldown = LocalPlayerManager.CooldownRemaining;
            string wait = cooldown > 0f ? $" ({Mathf.CeilToInt(cooldown)}s)" : string.Empty;
            panel.Hint(CasterConfig.PlayerName);
            panel.Button($"Set Name{wait}", () => LocalPlayerManager.ChangeName(playerName), playerName.Length > 0 && cooldown <= 0f);
            panel.Hint("Send the name to the game. The game limits how often it can change.");
            LocalPlayerManager.Red = panel.Slider("Red", LocalPlayerManager.Red, 0f, 1f);
            panel.Hint(CasterConfig.PlayerRed);
            LocalPlayerManager.Green = panel.Slider("Green", LocalPlayerManager.Green, 0f, 1f);
            panel.Hint(CasterConfig.PlayerGreen);
            LocalPlayerManager.Blue = panel.Slider("Blue", LocalPlayerManager.Blue, 0f, 1f);
            panel.Hint(CasterConfig.PlayerBlue);
            panel.ColorSwatch(new Color(LocalPlayerManager.Red, LocalPlayerManager.Green, LocalPlayerManager.Blue));
            panel.Button($"Apply Color{wait}", LocalPlayerManager.ChangeColor, cooldown <= 0f);
            panel.Hint("Send the colour to the game. The game limits how often it can change.");
            LocalPlayerManager.microphoneStatus = panel.Toggle("Microphone", LocalPlayerManager.microphoneStatus, "All Chat", "Push To Talk");
            panel.Hint(CasterConfig.Microphone);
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
            CasterConfig.DisableVSync.Value = panel.Toggle("Disable VSync", CasterConfig.DisableVSync.Value);
            panel.Hint(CasterConfig.DisableVSync);
            CasterConfig.UncapFps.Value = panel.Toggle("Uncap FPS", CasterConfig.UncapFps.Value);
            panel.Hint(CasterConfig.UncapFps);
            CasterConfig.DisableAfkKick.Value = panel.Toggle("Disable AFK Kick", CasterConfig.DisableAfkKick.Value);
            panel.Hint(CasterConfig.DisableAfkKick);
            NetworkedPlayerManager.bodyLerping = panel.Slider("Rig Interpolation", NetworkedPlayerManager.bodyLerping, 0.1f, 2.5f, "F2", "x");
            panel.Hint(CasterConfig.BodyLerping);
            DrawRigExaggeration(panel);
        }

        private static void DrawRigExaggeration(IPanelSurface panel)
        {
            ArmExaggeration.Enabled = panel.Toggle("Rig Exaggeration", ArmExaggeration.Enabled);
            panel.Hint(CasterConfig.RigExaggeration);
            if (!ArmExaggeration.Enabled) return;
            ArmExaggeration.Amount = panel.Slider("Arm Movement", ArmExaggeration.Amount, ArmExaggeration.MinimumAmount, ArmExaggeration.MaximumAmount, "F2", "x");
            panel.Hint(CasterConfig.RigExaggerationAmount);
            if (ReplaySession.IsCapturing) panel.Label("Paused while recording or keeping an instant replay");
        }

        internal void DrawUiControl(IPanelSurface panel)
        {
            DrawUiScale(panel);
            CasterConfig.SnapPanels.Value = panel.Toggle("Panel Snapping", CasterConfig.SnapPanels.Value);
            panel.Hint(CasterConfig.SnapPanels);
            CasterConfig.HoverHelp.Value = panel.Toggle("Hover Help", CasterConfig.HoverHelp.Value);
            panel.Hint(CasterConfig.HoverHelp);
            DrawThemes(panel);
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

        private void DrawThemes(IPanelSurface panel)
        {
            panel.Label($"Current: {ColorSpace.Current.Name}");
            themeScroll = panel.ScrollArea(themeScroll, Panel.ListHeight, ColorSpace.Themes.Length, () =>
            {
                for (int i = 0; i < ColorSpace.Themes.Length; i++)
                    panel.Button(ColorSpace.Themes[i].Name, themeButtons[i]);
            });
        }

        internal void DrawPresets(IPanelSurface panel)
        {
            if (presetsDirty) RefreshPresets();

            bool autoSave = panel.Toggle("Autosave", CasterConfig.AutoSave.Value);
            panel.Hint(CasterConfig.AutoSave);
            if (autoSave != CasterConfig.AutoSave.Value)
            {
                CasterConfig.AutoSave.Value = autoSave;
                CasterConfig.ForceSave();
            }
            panel.Button("Save Settings", CasterConfig.ForceSave);
            panel.Hint("Write the current settings to disk now.");

            presetName = panel.TextField(presetName, PresetNameLength, Presets.Sanitize);
            panel.Button("Save Preset", SaveCurrentPreset, presetName.Trim().Length > 0 && !Presets.IsReserved(presetName.Trim()));
            panel.Hint("Save every setting under the name above, to load again later.");

            if (presetNames.Length == 0)
            {
                panel.Label("No presets saved.");
                return;
            }
            panel.Button($"Desktop Default: {DefaultPresetName(PresetPlatform.Desktop)}", nextDesktopDefault, previousDesktopDefault);
            panel.Hint("The preset loaded when the game starts without a headset. Right click to step back.");
            panel.Button($"VR Default: {DefaultPresetName(PresetPlatform.Vr)}", nextVrDefault, previousVrDefault);
            panel.Hint("The preset loaded when the game starts in a headset. Right click to step back.");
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
                    });
                }
            });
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
                panel.Button("Save", () => CommitRename(name), renameText.Trim().Length > 0 && !Presets.IsReserved(renameText.Trim()));
                panel.Button("x", () => renaming = null);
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
