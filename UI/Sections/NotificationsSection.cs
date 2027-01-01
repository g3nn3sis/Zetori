// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;
using Zetori.Base.Config;
using Zetori.Functions;
using Zetori.GameCamera.Vr;
using Zetori.UI.Toasts;

namespace Zetori.UI.Sections
{
    internal static class NotificationsSection
    {
        private static readonly string[] Corners = { "Bottom Right", "Bottom Left", "Top Right", "Top Left" };
        private static readonly Action showTest = Toast.ShowTest;

        internal static void Draw(IControlSurface surface)
        {
            bool enabled = surface.Toggle("Notifications", CasterConfig.Toasts.Value);
            surface.Hint(CasterConfig.Toasts);
            CasterConfig.Toasts.Value = enabled;
            DrawPlacement(surface, enabled);
            surface.Button("Show Test", showTest, enabled);
            surface.Hint("Show an example notification to check where it appears.");
            if (VrCameraRig.HeadsetActive && surface.Fold("Headset")) surface.Indented(() => DrawHeadset(surface, enabled));
            if (surface.Fold("Timing")) surface.Indented(() => DrawTiming(surface, enabled));
            if (surface.Fold("Topics")) surface.Indented(() => DrawTopics(surface, enabled));
        }

        private static void DrawPlacement(IControlSurface surface, bool enabled)
        {
            int current = (int)CasterConfig.ToastPosition.Value;
            int chosen = surface.Choice("Window Position", current, Corners, enabled);
            surface.Hint(CasterConfig.ToastPosition);
            if (chosen != current && chosen >= 0 && chosen < Corners.Length) CasterConfig.ToastPosition.Value = (ToastCorner)chosen;
            CasterConfig.ToastScale.Value = surface.Slider("Window Size", CasterConfig.ToastScale.Value, 0.75f, 2f, "F2", "x", interactable: enabled);
            surface.Hint(CasterConfig.ToastScale);
        }

        private static void DrawHeadset(IControlSurface surface, bool enabled)
        {
            CasterConfig.ToastHeadsetScale.Value = surface.Slider("Headset Size", CasterConfig.ToastHeadsetScale.Value, 0.75f, 3f, "F2", "x", interactable: enabled);
            surface.Hint(CasterConfig.ToastHeadsetScale);
            CasterConfig.ToastHeadsetOpacity.Value = surface.Slider("Headset Opacity", CasterConfig.ToastHeadsetOpacity.Value, 0.2f, 1f, "P0", interactable: enabled);
            surface.Hint(CasterConfig.ToastHeadsetOpacity);
            CasterConfig.ToastHeadsetY.Value = surface.Slider("Headset Height", CasterConfig.ToastHeadsetY.Value, -40f, 40f, "F0", "cm", interactable: enabled);
            surface.Hint(CasterConfig.ToastHeadsetY);
            CasterConfig.ToastHeadsetX.Value = surface.Slider("Headset Sideways", CasterConfig.ToastHeadsetX.Value, -40f, 40f, "F0", "cm", interactable: enabled);
            surface.Hint(CasterConfig.ToastHeadsetX);
            CasterConfig.ToastScreenMatchesHeadset.Value = surface.Toggle("Match Headset On Screen", CasterConfig.ToastScreenMatchesHeadset.Value, interactable: enabled);
            surface.Hint(CasterConfig.ToastScreenMatchesHeadset);
        }

        private static void DrawTiming(IControlSurface surface, bool enabled)
        {
            CasterConfig.ToastSeconds.Value = surface.Slider("Duration", CasterConfig.ToastSeconds.Value, 1f, 10f, "F1", " s", 0.2f, enabled);
            surface.Hint(CasterConfig.ToastSeconds);
            CasterConfig.ToastLimit.Value = Mathf.RoundToInt(surface.Slider("Max Shown", CasterConfig.ToastLimit.Value, 1f, 8f, "F0", step: 1f, interactable: enabled));
            surface.Hint(CasterConfig.ToastLimit);
        }

        private static void DrawTopics(IControlSurface surface, bool enabled)
        {
            surface.Label("Notify Me About");
            DrawTopic(surface, "Room", CasterConfig.ToastRoom, enabled);
            DrawTopic(surface, "Players", CasterConfig.ToastPlayers, enabled);
            DrawTopic(surface, "Recording", CasterConfig.ToastRecording, enabled);
            DrawTopic(surface, "Replays", CasterConfig.ToastReplays, enabled);
            DrawTopic(surface, "Presets & Undo", CasterConfig.ToastPresets, enabled);
            if (FunctionLoader.Shows(SectionId.CheatAlerts)) DrawTopic(surface, "Cheat Alerts", CasterConfig.CheatAlerts, enabled);
        }

        private static void DrawTopic(IControlSurface surface, string label, ConfigEntry<bool> entry, bool enabled)
        {
            entry.Value = surface.Toggle(label, entry.Value, interactable: enabled);
            surface.Hint(entry);
        }
    }
}
