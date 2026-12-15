// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Controls
{
    internal sealed partial class SortableTable
    {
        public void Draw(float rowHeight = 26f)
        {
            if (headers.Length == 0) return;
            Rect area = GUILayoutUtility.GetRect(0f, 10000f, rowHeight, rowHeight);
            float width = area.width / headers.Length;
            for (int i = 0; i < headers.Length; i++)
            {
                string label = i != column ? headers[i] : reverse ? descending[i] : ascending[i];
                if (GUI.Button(new Rect(area.x + i * width, area.y, width, rowHeight), label))
                    Sort(i, i == column && !reverse);
            }
            foreach (int row in order)
            {
                area = GUILayoutUtility.GetRect(0f, 10000f, rowHeight, rowHeight);
                for (int i = 0; i < headers.Length; i++)
                    GUI.Label(new Rect(area.x + i * width, area.y, width, rowHeight), rows[row, i]);
            }
        }
    }
}
