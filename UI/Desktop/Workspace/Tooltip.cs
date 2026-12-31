// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class Tooltip : IDisposable
    {
        private readonly WindowHost context;
        private readonly GUIContent caption = new();
        private readonly int id = WindowIds.Next();
        private readonly GUI.WindowFunction paint;
        private string reported = "";
        private GUIStyle? style;
        private int revision = -1;
        private float width, height;
        private int frame = -2;
        private bool focused;

        internal Tooltip(WindowHost host)
        {
            context = host;
            paint = _ =>
            {
                if (context.Theme.Gloss) DrawGloss(new Rect(0, 0, width, height));
                GUI.Label(new Rect(6, 4, width - 12, height - 8), caption, style);
            };
        }

        internal void Report(string text, bool atFocus)
        {
            reported = text;
            focused = atFocus;
            frame = Time.frameCount;
        }

        internal void Draw()
        {
            if (Event.current.type != EventType.Layout && Event.current.type != EventType.Repaint || Time.frameCount - frame > 1) return;
            GUI.Window(id, Place(), paint, GUIContent.none, context.Theme.Gloss ? GUIStyle.none : context.Theme.Skin.box);
            GUI.BringWindowToFront(id);
        }

        internal void Paint()
        {
            if (Event.current.type != EventType.Repaint || frame != Time.frameCount) return;
            Rect box = Place();
            if (context.Theme.Gloss) DrawGloss(box);
            else GUI.Box(box, GUIContent.none, context.Theme.Skin.box);
            GUI.Label(new Rect(box.x + 6, box.y + 4, box.width - 12, box.height - 8), caption, style);
        }

        private void DrawGloss(Rect box)
        {
            PanelSkin skin = context.Theme.Look(context.Scale).Skin;
            skin.DrawFrame(box, 0, 0, least: skin.Covering);
        }

        private Rect Place()
        {
            caption.text = reported;
            if (revision != context.Theme.SkinRevision)
            {
                revision = context.Theme.SkinRevision;
                style = new GUIStyle(context.Theme.Skin.label) { wordWrap = true };
            }
            float w = Screen.width / context.Scale, h = Screen.height / context.Scale;
            width = Mathf.Min(w, Mathf.Min(320, style!.CalcSize(caption).x + 18));
            height = style.CalcHeight(caption, width - 12) + 8;
            Vector2 p = Event.current.mousePosition;
            float x = p.x + 14, below = p.y + 20, above = p.y - height - 4;
            if (focused && context.Focus.Current is { Area: var control })
            {
                x = control.x;
                below = control.yMax + 4;
                above = control.y - height - 4;
            }
            return new Rect(Mathf.Clamp(x, 0, w - width), below + height + 2 > h ? Mathf.Max(0, above) : below, width, height);
        }

        public void Dispose() => style = null;
    }
}
