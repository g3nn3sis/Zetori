// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal readonly struct WindowCaption
    {
        internal readonly Rect Area;
        internal readonly string Text;
        internal readonly GUIStyle Style;
        internal readonly int Size;
        internal readonly Color Tint;
        internal readonly Color? Ink;
        internal readonly bool Enabled;
        private readonly bool exact;

        internal WindowCaption(Rect area, string text, GUIStyle style, int size, Color? ink, bool full)
        {
            Area = area;
            Text = text;
            Style = style;
            Size = size;
            Ink = ink;
            Tint = GUI.color;
            Enabled = full || GUI.enabled;
            exact = full;
        }

        internal void Draw(GUIContent content)
        {
            int size = Style.fontSize;
            Color ink = Style.normal.textColor;
            content.text = Text;
            GUI.color = exact ? Tint * (Ink ?? ink) : Tint;
            GUI.enabled = Enabled;
            try
            {
                if (Size != size) Style.fontSize = Size;
                if (exact) Style.normal.textColor = Color.white;
                else if (Ink is { } chosen) Style.normal.textColor = chosen;
                Style.Draw(Area, content, false, false, false, false);
            }
            finally
            {
                if (exact || Ink.HasValue) Style.normal.textColor = ink;
                if (Size != size) Style.fontSize = size;
            }
        }
    }
}
