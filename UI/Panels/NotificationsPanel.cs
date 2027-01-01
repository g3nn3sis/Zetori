// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;
using Zetori.Base.Config;
using Zetori.Functions;
using Zetori.GameCamera.Vr;
using Zetori.UI.Toasts;

namespace Zetori.UI.Panels
{
    internal static class NotificationsPanel
    {
        private static readonly string[] Corners = { "Bottom Right", "Bottom Left", "Top Right", "Top Left" };
        private static readonly Action showTest = Toast.ShowTest;

        internal static void Draw(IPanelSurface panel)
        {
            bool enabled = panel.Toggle("Notifications", CasterConfig.Toasts.Value);
            panel.Hint(CasterConfig.Toasts);
            CasterConfig.Toasts.Value = enabled;
            DrawPlacement(panel, enabled);
            panel.Button("Show Test", showTest, enabled);
            panel.Hint("Show an example notification to check where it appears.");
            if (VrCameraRig.HeadsetActive && panel.Fold("Headset")) panel.Indented(() => DrawHeadset(panel, enabled));
            if (panel.Fold("Timing")) panel.Indented(() => DrawTiming(panel, enabled));
            if (panel.Fold("Topics")) panel.Indented(() => DrawTopics(panel, enabled));
        }

        private static void DrawPlacement(IPanelSurface panel, bool enabled)
        {
            int current = (int)CasterConfig.ToastPosition.Value;
            int chosen = panel.Choice("Window Position", current, Corners, enabled);
            panel.Hint(CasterConfig.ToastPosition);
            if (chosen != current && chosen >= 0 && chosen < Corners.Length) CasterConfig.ToastPosition.Value = (ToastCorner)chosen;
            CasterConfig.ToastScale.Value = panel.Slider("Window Size", CasterConfig.ToastScale.Value, 0.75f, 2f, "F2", "x", interactable: enabled);
            panel.Hint(CasterConfig.ToastScale);
        }

        private static void DrawHeadset(IPanelSurface panel, bool enabled)
        {
            CasterConfig.ToastHeadsetScale.Value = panel.Slider("Headset Size", CasterConfig.ToastHeadsetScale.Value, 0.75f, 3f, "F2", "x", interactable: enabled);
            panel.Hint(CasterConfig.ToastHeadsetScale);
            CasterConfig.PanelOpacity.Value = panel.Slider("Headset Opacity", CasterConfig.PanelOpacity.Value, 0.2f, 1f, "P0", interactable: enabled);
            panel.Hint(CasterConfig.PanelOpacity);
            CasterConfig.ToastHeadsetY.Value = panel.Slider("Headset Height", CasterConfig.ToastHeadsetY.Value, -40f, 40f, "F0", "cm", interactable: enabled);
            panel.Hint(CasterConfig.ToastHeadsetY);
            CasterConfig.ToastHeadsetX.Value = panel.Slider("Headset Sideways", CasterConfig.ToastHeadsetX.Value, -40f, 40f, "F0", "cm", interactable: enabled);
            panel.Hint(CasterConfig.ToastHeadsetX);
            CasterConfig.ToastScreenMatchesHeadset.Value = panel.Toggle("Match Headset On Screen", CasterConfig.ToastScreenMatchesHeadset.Value, interactable: enabled);
            panel.Hint(CasterConfig.ToastScreenMatchesHeadset);
        }

        private static void DrawTiming(IPanelSurface panel, bool enabled)
        {
            CasterConfig.ToastSeconds.Value = panel.Slider("Duration", CasterConfig.ToastSeconds.Value, 1f, 10f, "F1", " s", 0.2f, enabled);
            panel.Hint(CasterConfig.ToastSeconds);
            CasterConfig.ToastLimit.Value = Mathf.RoundToInt(panel.Slider("Max Shown", CasterConfig.ToastLimit.Value, 1f, 8f, "F0", step: 1f, interactable: enabled));
            panel.Hint(CasterConfig.ToastLimit);
        }

        private static void DrawTopics(IPanelSurface panel, bool enabled)
        {
            panel.Label("Notify Me About");
            DrawTopic(panel, "Room", CasterConfig.ToastRoom, enabled);
            DrawTopic(panel, "Players", CasterConfig.ToastPlayers, enabled);
            DrawTopic(panel, "Recording", CasterConfig.ToastRecording, enabled);
            DrawTopic(panel, "Replays", CasterConfig.ToastReplays, enabled);
            DrawTopic(panel, "Presets & Undo", CasterConfig.ToastPresets, enabled);
            if (FunctionLoader.Shows(PanelId.CheatAlerts)) DrawTopic(panel, "Cheat Alerts", CasterConfig.CheatAlerts, enabled);
        }

        private static void DrawTopic(IPanelSurface panel, string label, ConfigEntry<bool> entry, bool enabled)
        {
            entry.Value = panel.Toggle(label, entry.Value, interactable: enabled);
            panel.Hint(entry);
        }
    }
}
