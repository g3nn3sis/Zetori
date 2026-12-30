// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class PanelAppearance : IDisposable
    {
        private const int MeasureCapacity = 4096;
        private int revision = -1;

        internal float Scale { get; private set; }

        internal PanelSkin Skin { get; } = new();

        internal MeasureCache<(string Text, float Width, GUIStyle Style), int> Sizes { get; } = new(MeasureCapacity);

        internal MeasureCache<(string Text, float Width, GUIStyle Style), float> Heights { get; } = new(MeasureCapacity);

        internal MeasureCache<(string Text, GUIStyle Style), float> Widths { get; } = new(MeasureCapacity);

        internal GUIStyle? Title { get; private set; }

        internal GUIStyle? Flat { get; private set; }

        internal GUIStyle? Row { get; private set; }

        internal GUIStyle? Value { get; private set; }

        internal GUIStyle? Centred { get; private set; }

        internal GUIStyle? Strong { get; private set; }

        internal GUIStyle? About { get; private set; }

        internal GUIStyle? Entry { get; private set; }

        internal void Ensure(Theme theme, float uiScale)
        {
            Skin.Ensure(theme, uiScale);
            if (revision == theme.SkinRevision && Scale == uiScale) return;
            GUISkin skin = theme.Skin;
            Sizes.Clear();
            Heights.Clear();
            Widths.Clear();
            Title = Text(skin.label, TextAnchor.MiddleLeft, new RectOffset());
            Title.fontStyle = FontStyle.Bold;
            Title.fontSize = theme.FontSize + 1;
            Flat = Text(skin.button, TextAnchor.MiddleCenter, new RectOffset(3, 3, 1, 1));
            Clear(Flat);
            if (theme.Gloss) Flat.fixedHeight = 0;
            Row = Text(skin.label, TextAnchor.MiddleLeft, new RectOffset(theme.Gloss ? 0 : 5, 2, 0, 0));
            About = new GUIStyle(skin.label) { alignment = TextAnchor.UpperLeft, fontSize = skin.label.fontSize - 1, margin = new RectOffset() };
            Value = Text(skin.label, TextAnchor.MiddleRight, new RectOffset(2, 2, 0, 0));
            Value.fontStyle = FontStyle.Bold;
            Centred = Text(skin.label, TextAnchor.MiddleCenter, new RectOffset());
            Strong = new GUIStyle(Centred) { fontStyle = FontStyle.Bold };
            Entry = new GUIStyle(skin.textField)
            {
                clipping = TextClipping.Clip,
                padding = new RectOffset(4, 4, 1, 1),
                margin = new RectOffset(),
                alignment = theme.Gloss ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter,
                fixedHeight = 0
            };
            if (theme.Gloss) Entry.padding = new RectOffset(9, 9, 1, 1);
            Clear(Entry);
            revision = theme.SkinRevision;
            Scale = uiScale;
        }

        private static GUIStyle Text(GUIStyle basis, TextAnchor alignment, RectOffset padding) => new(basis)
        {
            alignment = alignment,
            wordWrap = false,
            clipping = TextClipping.Clip,
            padding = padding,
            margin = new RectOffset()
        };

        private static void Clear(GUIStyle style)
        {
            style.normal.background = style.hover.background = style.active.background = style.focused.background = null;
            style.onNormal.background = style.onHover.background = style.onActive.background = style.onFocused.background = null;
        }

        public void Dispose()
        {
            Skin.Dispose();
            revision = -1;
        }
    }
}
