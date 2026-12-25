// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.Obs;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal static class ObsAutomationControls
    {
        private const int SceneLength = 128;
        private const string LeaveAlone = "Leave Alone";

        private static ObsSettings Settings => CasterConfig.Obs;

        internal static void Draw(IPanelSurface panel, ObsStatus? status)
        {
            Settings.Automation.Value = panel.Toggle("Run Automation", Settings.Automation.Value);
            panel.Hint(Settings.Automation);
            for (int i = 0; i < ObsSettings.Triggers.Length; i++)
            {
                string label = ObsSettings.Label(ObsSettings.Triggers[i]);
                EnumChoice.Draw(panel, label, Settings.Action(i));
                if (Settings.Action(i).Value == ObsActionKind.SwitchScene) DrawScene(panel, $"{label} Scene", Settings.Scene(i), status);
            }
            panel.Label("Scene when the camera changes");
            foreach (CameraMode mode in (CameraMode[])Enum.GetValues(typeof(CameraMode)))
                DrawScene(panel, CameraLabel(mode), Settings.CameraScene(mode), status);
        }

        private static string CameraLabel(CameraMode mode) => mode switch
        {
            CameraMode.Camera => "VR Camera",
            CameraMode.Freecam => "Freecam",
            CameraMode.Web => "Camera Web",
            CameraMode.Path => "Camera Path",
            _ => $"{mode} Camera"
        };

        private static void DrawScene(IPanelSurface panel, string label, BepInEx.Configuration.ConfigEntry<string> entry, ObsStatus? status)
        {
            if (status == null || status.Scenes.Count == 0)
            {
                panel.Label(label);
                entry.Value = panel.TextField(entry.Value, SceneLength);
                panel.Hint(entry);
                return;
            }
            var names = new List<string> { LeaveAlone };
            names.AddRange(status.Scenes);
            if (entry.Value.Length > 0 && !names.Contains(entry.Value)) names.Add(entry.Value);
            int current = entry.Value.Length == 0 ? 0 : names.IndexOf(entry.Value);
            int chosen = panel.Choice(label, current, names);
            panel.Hint(entry);
            if (chosen != current && chosen >= 0 && chosen < names.Count) entry.Value = chosen == 0 ? string.Empty : names[chosen];
        }
    }
}
