// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;
using Zetori.Base.Config;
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
            panel.Button("Show Test", showTest, enabled && !VrCameraRig.HeadsetActive);
            panel.Hint("Show an example notification to check where it appears.");
            if (VrCameraRig.HeadsetActive) panel.Label("Notifications are hidden while a headset is in use.");
            if (panel.Fold("Timing")) panel.Indented(() => DrawTiming(panel, enabled));
            if (panel.Fold("Topics")) panel.Indented(() => DrawTopics(panel, enabled));
        }

        private static void DrawPlacement(IPanelSurface panel, bool enabled)
        {
            int current = (int)CasterConfig.ToastPosition.Value;
            int chosen = panel.Choice("Position", current, Corners, enabled);
            panel.Hint(CasterConfig.ToastPosition);
            if (chosen != current && chosen >= 0 && chosen < Corners.Length) CasterConfig.ToastPosition.Value = (ToastCorner)chosen;
            CasterConfig.ToastScale.Value = panel.Slider("Size", CasterConfig.ToastScale.Value, 0.75f, 2f, "F2", "x", interactable: enabled);
            panel.Hint(CasterConfig.ToastScale);
        }

        private static void DrawTiming(IPanelSurface panel, bool enabled)
        {
            CasterConfig.ToastSeconds.Value = panel.Slider("Duration", CasterConfig.ToastSeconds.Value, 1f, 10f, "F1", " s", 0.5f, enabled);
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
            DrawTopic(panel, "Photos", CasterConfig.ToastPhotos, enabled);
            DrawTopic(panel, "Presets & Undo", CasterConfig.ToastPresets, enabled);
        }

        private static void DrawTopic(IPanelSurface panel, string label, ConfigEntry<bool> entry, bool enabled)
        {
            entry.Value = panel.Toggle(label, entry.Value, interactable: enabled);
            panel.Hint(entry);
        }
    }
}
