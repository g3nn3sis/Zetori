// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class WindowSurface
    {
        private readonly Dictionary<float, GUILayoutOption[]> columnWidths = new();

        internal float LineStep => Line + Gap;

        internal float ControlGap => Gap;

        internal float Column(float width, Action draw)
        {
            if (!columnWidths.TryGetValue(width, out GUILayoutOption[] options))
                columnWidths.Add(width, options = new[] { GUILayout.Width(width) });
            float outer = indent;
            indent += Mathf.Max(0, Width - width);
            GUILayout.BeginVertical(options);
            try { draw(); }
            finally
            {
                GUILayout.EndVertical();
                indent = outer;
            }
            return Event.current.type == EventType.Repaint ? GUILayoutUtility.GetLastRect().height : 0;
        }
    }
}
