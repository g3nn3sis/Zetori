// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Controls
{
    internal sealed class ContextMenu
    {
        private Rect menu;

        public bool Open { get; private set; }

        public void Close() => Open = false;

        public int Draw(Rect trigger, IReadOnlyList<string> actions)
        {
            Event current = Event.current;
            if (current.type == EventType.MouseDown)
            {
                if (current.button == 1 && trigger.Contains(current.mousePosition))
                {
                    Open = true;
                    current.Use();
                }
                else if (current.button == 0 && !menu.Contains(current.mousePosition)) Close();
            }
            if (Open && current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
            {
                Close();
                current.Use();
            }
            if (!Open) return -1;
            int selected = -1;
            GUILayout.BeginVertical(GUI.skin.box);
            for (int i = 0; i < actions.Count; i++)
            {
                if (!GUILayout.Button(actions[i])) continue;
                selected = i;
                Close();
            }
            GUILayout.EndVertical();
            if (current.type == EventType.Repaint) menu = GUILayoutUtility.GetLastRect();
            return selected;
        }
    }
}
