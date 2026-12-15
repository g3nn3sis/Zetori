// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Controls
{
    internal sealed class ReorderList
    {
        private int source = -1;
        private int target;
        private int active;

        public void Cancel()
        {
            if (active != 0 && GUIUtility.hotControl == active) GUIUtility.hotControl = 0;
            active = 0;
            source = -1;
        }

        public bool Draw(IList<string> items, float rowHeight = 28f)
        {
            float height = rowHeight * items.Count;
            Rect area = GUILayoutUtility.GetRect(0f, 10000f, height, height);
            int id = GUIUtility.GetControlID(FocusType.Passive, area);
            Event current = Event.current;
            if (source >= items.Count || (source >= 0 && GUIUtility.hotControl != active)) Cancel();
            bool changed = false;
            if (current.GetTypeForControl(id) == EventType.MouseDown && current.button == 0 && area.Contains(current.mousePosition))
            {
                active = GUIUtility.hotControl = id;
                source = target = Index(area, current, rowHeight, items.Count);
                current.Use();
            }
            if (active == id && source >= 0)
            {
                if (current.type == EventType.MouseDrag)
                {
                    target = Index(area, current, rowHeight, items.Count);
                    current.Use();
                }
                else if (current.type == EventType.MouseUp || current.type == EventType.Ignore)
                {
                    if (current.type == EventType.MouseUp)
                    {
                        target = Index(area, current, rowHeight, items.Count);
                        if (area.Contains(current.mousePosition) && target != source)
                        {
                            string item = items[source];
                            int direction = target > source ? 1 : -1;
                            for (int i = source; i != target; i += direction) items[i] = items[i + direction];
                            items[target] = item;
                            changed = true;
                        }
                        current.Use();
                    }
                    Cancel();
                }
            }
            for (int i = 0; i < items.Count; i++)
            {
                Rect row = new Rect(area.x, area.y + i * rowHeight, area.width, rowHeight);
                GUI.Box(row, items[i]);
                if (source >= 0 && target == i)
                    GUI.DrawTexture(new Rect(row.x, source < target ? row.yMax - 2f : row.y, row.width, 2f), Texture2D.whiteTexture);
            }
            return changed;
        }

        private static int Index(Rect area, Event current, float height, int count) =>
            Mathf.Clamp(Mathf.FloorToInt((current.mousePosition.y - area.y) / height), 0, count - 1);
    }
}
