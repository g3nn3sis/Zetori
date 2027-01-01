// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.InGame.Feedback;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppRegion
    {
        private const float Tallest = 30000, BarRoom = 12, WheelStep = 23, HeadingMargin = 6;
        private readonly InGameScrollGlide glide = new InGameScrollGlide();
        private readonly string title;
        private float extent;

        internal AppRegion(string title) => (this.title, State) = (title, new WindowState(title + "-"));

        internal WindowState State { get; }

        internal void Reset() => glide.Snap(0);

        internal void Draw(WindowSurface window, Rect view, float left, float right, Vector2 drift, bool still, Color fade, Action<IControlSurface> content)
        {
            Event e = Event.current;
            if (e.type == EventType.Repaint)
            {
                float most = Mathf.Max(0, extent - view.height);
                if (still) glide.Snap(Mathf.Clamp(glide.Target, 0, most));
                else glide.Step(Time.unscaledDeltaTime, most);
            }
            float offset = window.BeginView(view, glide.Value);
            int first = window.Navigation.Cursor;
            try
            {
                float top = GUIUtility.GUIToScreenPoint(Vector2.zero).y;
                float height = window.Card(State, new Rect(left + drift.x, drift.y, Mathf.Max(1, view.width - left - right), Tallest), AppCanvas.Bleed, content, title);
                if (height > 0) extent = height + right;
                Vector2 follow = new Vector2(0, offset);
                window.Navigation.FollowScroll(ref follow, first, view.height);
                if (follow.y != offset) glide.Aim(follow.y);
                if (window.TakeFound() is { } found) glide.Aim(found - top - HeadingMargin);
            }
            finally { window.EndView(); }
            window.ScrollFades(view, offset, extent, fade);
            if (e.type == EventType.ScrollWheel && GUI.enabled && window.Over(view))
            {
                glide.Aim(glide.Target + e.delta.y * WheelStep);
                e.Use();
            }
            if (window.ScrollBar(new Rect(view.xMax - BarRoom, view.y, BarRoom - 2, view.height), offset, view.height, extent) is { } moved) glide.Snap(moved);
        }
    }
}
