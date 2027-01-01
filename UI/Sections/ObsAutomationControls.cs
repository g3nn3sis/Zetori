// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.Obs;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections
{
    internal static class ObsAutomationControls
    {
        private const int SceneLength = 128;
        private const string LeaveAlone = "Leave Alone";

        private static ObsSettings Settings => CasterConfig.Obs;

        internal static void Draw(IControlSurface surface, ObsStatus? status)
        {
            Settings.Automation.Value = surface.Toggle("Run Automation", Settings.Automation.Value);
            surface.Hint(Settings.Automation);
            for (int i = 0; i < ObsSettings.Triggers.Length; i++)
            {
                string label = ObsSettings.Label(ObsSettings.Triggers[i]);
                EnumChoice.Draw(surface, label, Settings.Action(i));
                if (Settings.Action(i).Value == ObsActionKind.SwitchScene) DrawScene(surface, $"{label} Scene", Settings.Scene(i), status);
            }
            surface.Label("Scene when the camera changes");
            foreach (CameraMode mode in (CameraMode[])Enum.GetValues(typeof(CameraMode)))
                DrawScene(surface, CameraLabel(mode), Settings.CameraScene(mode), status);
        }

        private static string CameraLabel(CameraMode mode) => mode switch
        {
            CameraMode.Camera => "VR Camera",
            CameraMode.Freecam => "Freecam",
            CameraMode.Web => "Camera Web",
            CameraMode.Path => "Camera Path",
            _ => $"{mode} Camera"
        };

        private static void DrawScene(IControlSurface surface, string label, BepInEx.Configuration.ConfigEntry<string> entry, ObsStatus? status)
        {
            if (status == null || status.Scenes.Count == 0)
            {
                surface.Label(label);
                entry.Value = surface.TextField(entry.Value, SceneLength);
                surface.Hint(entry);
                return;
            }
            var names = new List<string> { LeaveAlone };
            names.AddRange(status.Scenes);
            if (entry.Value.Length > 0 && !names.Contains(entry.Value)) names.Add(entry.Value);
            int current = entry.Value.Length == 0 ? 0 : names.IndexOf(entry.Value);
            int chosen = surface.Choice(label, current, names);
            surface.Hint(entry);
            if (chosen != current && chosen >= 0 && chosen < names.Count) entry.Value = chosen == 0 ? string.Empty : names[chosen];
        }
    }
}
