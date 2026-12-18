// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Runtime.CompilerServices;
using Rinoka.Controls;
using UnityEngine;
using Zetori.GameCamera.Vr;
using Zetori.Shared.Importing;
using Zetori.UI.InGame;

namespace Zetori.UI.Panels.Controls
{
    internal static class ImportControls
    {
        private const string PickOnScreen = "Pick the file in the window on your PC screen.";
        private static readonly ConditionalWeakTable<object, PathPicker> pickers = new ConditionalWeakTable<object, PathPicker>();

        internal static bool Draw<T>(IPanelSurface panel, FileImport<T> import, string label, string hint) where T : class
        {
            bool imported;
            if (panel is Panel desktop)
            {
                imported = Event.current.type == EventType.Layout && import.Poll();
                DrawDesktop(desktop, import, label, hint);
            }
            else if (panel is InGameSurface)
            {
                imported = import.Poll();
                panel.Button(label, import.PickForHeadset, !import.IsRunning);
                panel.Hint(hint);
                if (import.IsRunning && VrCameraRig.HeadsetActive) panel.Label(PickOnScreen);
            }
            else
            {
                panel.Button(label, null, false);
                panel.Hint(hint);
                return false;
            }
            if (import.Status is string status) panel.Label(status);
            return imported;
        }

        private static void DrawDesktop<T>(Panel panel, FileImport<T> import, string label, string hint) where T : class
        {
            if (import.IsRunning)
            {
                panel.Button(label, null, false);
                panel.Hint(hint);
                return;
            }
            if (!pickers.TryGetValue(import, out PathPicker picker))
            {
                string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                picker = new PathPicker(false, downloads) { Extensions = import.Extensions };
                pickers.Add(import, picker);
            }
            Event current = Event.current;
            bool releasing = GUI.enabled && current.type == EventType.MouseUp && current.button == 0;
            if (picker.Draw(label) is string source) import.Start(source);
            if (releasing && current.type == EventType.Used)
            {
                panel.FinishTyping();
                import.ClearStatus();
            }
            if (current.type == EventType.Repaint) Panel.CustomHint(GUILayoutUtility.GetLastRect(), hint);
        }
    }
}
