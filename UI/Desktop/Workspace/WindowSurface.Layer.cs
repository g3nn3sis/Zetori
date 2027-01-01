// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class WindowSurface
    {
        private readonly List<WindowCaption> captions = new();
        private readonly GUIContent written = new();
        private bool layered;

        private void Write(Rect area, string text, GUIStyle style, int? size = null, Color? ink = null)
        {
            if (Event.current.type != EventType.Repaint || area.width <= 0 || Shell != null && !QuadBatch.Sees(area)) return;
            captions.Add(new WindowCaption(area, text, style, size ?? style.fontSize, ink, Shell != null));
            if (!layered) Print();
        }

        private void Print()
        {
            if (captions.Count == 0) return;
            Color color = GUI.color;
            bool enabled = GUI.enabled;
            try
            {
                foreach (WindowCaption caption in captions) caption.Draw(written);
            }
            finally
            {
                captions.Clear();
                GUI.color = color;
                GUI.enabled = enabled;
            }
        }

        internal void Settle()
        {
            if (!layered) return;
            skin.Settle();
            Print();
        }
    }
}
