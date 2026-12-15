// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop
{
    internal sealed class PanelNavigation
    {
        private int focus = -1;
        private int count;
        private int index;
        private bool active;
        private bool available;

        internal void Clear()
        {
            active = false;
            focus = -1;
        }

        internal void Activate()
        {
            active = true;
            focus = 0;
        }

        internal void Begin(bool pressing, bool typing)
        {
            Event current = Event.current;
            if (current.rawType == EventType.MouseDown)
            {
                active = pressing;
                focus = -1;
            }
            available = active && !typing && GUI.enabled;
            index = 0;
            if (!available || count == 0 || current.type != EventType.KeyDown || current.control || current.alt) return;
            if (current.keyCode == KeyCode.Tab)
            {
                focus = current.shift ? (focus <= 0 ? count - 1 : focus - 1) : (focus + 1) % count;
                current.Use();
            }
            else if (current.keyCode == KeyCode.Escape && focus >= 0)
            {
                focus = -1;
                current.Use();
            }
        }

        internal void End()
        {
            if (Event.current.type != EventType.Repaint) return;
            count = index;
            if (focus >= count) focus = -1;
        }

        internal bool Press(Rect area)
        {
            if (!Focused(area)) return false;
            Event current = Event.current;
            if (current.keyCode != KeyCode.Space && current.keyCode != KeyCode.Return) return false;
            current.Use();
            return true;
        }

        internal int Step(Rect area)
        {
            if (!Focused(area)) return 0;
            Event current = Event.current;
            int direction = current.keyCode switch
            {
                KeyCode.LeftArrow or KeyCode.DownArrow => -1,
                KeyCode.RightArrow or KeyCode.UpArrow => 1,
                _ => 0
            };
            if (direction != 0) current.Use();
            return direction;
        }

        private bool Focused(Rect area)
        {
            if (!GUI.enabled || index++ != focus || !available) return false;
            Event current = Event.current;
            if (current.type == EventType.Repaint)
            {
                GUI.DrawTexture(new Rect(area.x, area.y, 2f, area.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(area.xMax - 2f, area.y, 2f, area.height), Texture2D.whiteTexture);
            }
            return current.type == EventType.KeyDown && !current.control && !current.alt;
        }
    }
}
