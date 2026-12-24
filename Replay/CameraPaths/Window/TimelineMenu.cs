// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI;

namespace Zetori.Replay.CameraPaths.Window
{
    internal sealed class TimelineMenu
    {
        private const float Width = 150f;
        private const float ItemHeight = 20f;
        private const float Padding = 4f;

        private readonly List<(string Label, Action Choose)> items = new List<(string, Action)>();
        private Rect area;

        internal bool Open => items.Count > 0;

        internal void Show(Vector2 at, IEnumerable<(string Label, Action Choose)> choices)
        {
            items.Clear();
            items.AddRange(choices);
            float height = items.Count * ItemHeight + Padding * 2f;
            float y = at.y + height > UiScale.Height ? at.y - height : at.y;
            area = new Rect(Mathf.Min(at.x, UiScale.Width - Width), y, Width, height);
        }

        internal void Close() => items.Clear();

        internal void HandleInput(Event e)
        {
            if (!Open) return;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                Close();
                e.Use();
                return;
            }
            if (e.type != EventType.MouseDown) return;
            if (area.Contains(e.mousePosition))
            {
                int index = (int)((e.mousePosition.y - area.y - Padding) / ItemHeight);
                if (index >= 0 && index < items.Count)
                {
                    Action choose = items[index].Choose;
                    Close();
                    choose();
                }
            }
            else Close();
            e.Use();
        }

        internal void Draw(GUIStyle box, GUIStyle label)
        {
            if (!Open || Event.current.type != EventType.Repaint) return;
            DesktopDecoration.Background(area, box);
            for (int i = 0; i < items.Count; i++)
            {
                var item = new Rect(area.x + Padding, area.y + Padding + i * ItemHeight, area.width - Padding * 2f, ItemHeight);
                bool hovered = item.Contains(Event.current.mousePosition);
                GUI.Label(item, hovered ? "> " + items[i].Label : items[i].Label, label);
            }
        }
    }
}
