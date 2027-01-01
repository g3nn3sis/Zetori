// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace;

namespace Zetori.UI.Desktop
{
    internal sealed partial class DesktopSurface
    {
        internal const float Gutter = 10f;
        private static readonly Action endColumns = GUILayout.EndHorizontal;

        private WindowSurface View => Surface as WindowSurface ?? throw new InvalidOperationException("This control needs a desktop window.");

        internal float LineStep => View.LineStep;

        internal float ControlGap => View.ControlGap;

        internal float ContentWidth => View.AvailableWidth;

        public void BeginStrip(SwipeStrip shown) => View.BeginStrip(shown);

        public void EndStrip() => View.EndStrip();

        public void StripScroller(SwipeStrip scrolled) => View.StripScroller(scrolled);

        public void Tab(string title, int icon, bool selected, Action onClick) => View.Tab(title, icon, selected, onClick);

        public void Tile(string name, bool selected, Thumbnail thumbnail, Action select, bool enabled) =>
            View.Tile(name, selected, thumbnail, select, enabled);

        internal void OutlineLast() => View.OutlineLast();

        internal void Notice(string text, float height) => View.Notice(text, height);

        internal static ControlRow Columns()
        {
            GUILayout.BeginHorizontal();
            return new ControlRow(endColumns);
        }

        internal static void NextColumn() => GUILayout.Space(Gutter);

        internal float Column(float width, Action draw) => View.Column(width, draw);

        internal MirrorTouch Mirror(Texture? image, float height, string notice) => View.Mirror(image, height, notice);

        internal string SearchField(string text, int maxLength, string placeholder) => View.SearchField(text, maxLength, placeholder);

        internal int Stepper(string caption, bool available) => View.Stepper(caption, available);
    }
}
