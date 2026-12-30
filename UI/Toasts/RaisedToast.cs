// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Toasts
{
    internal sealed class RaisedToast
    {
        private const float ShadowRoom = 12f;
        private readonly int id = WindowIds.Next();
        private readonly GUI.WindowFunction paint;
        private Action<Rect>? body;
        private Vector2 size;
        private Color tint;

        internal RaisedToast() => paint = _ => Paint();

        internal void Draw(Rect area, Action<Rect> draw)
        {
            body = draw;
            size = area.size;
            tint = GUI.color;
            GUI.Window(id, new Rect(area.x - ShadowRoom, area.y - ShadowRoom, area.width + ShadowRoom * 2f, area.height + ShadowRoom * 2f), paint, GUIContent.none, GUIStyle.none);
            GUI.BringWindowToFront(id);
        }

        private void Paint()
        {
            Color previous = GUI.color;
            GUI.color = tint;
            try { body?.Invoke(new Rect(ShadowRoom, ShadowRoom, size.x, size.y)); }
            finally { GUI.color = previous; }
        }
    }
}
