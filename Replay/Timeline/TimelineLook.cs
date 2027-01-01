// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.Replay.Timeline
{
    internal sealed class TimelineLook : IDisposable
    {
        private const float LeastOpacity = 0.45f;
        private const float HoverLight = 0.16f, PressedLight = 0.32f;
        private const float AppRail = 4f, AppKnob = 14f, KnobInset = 4f;
        private const int FontSize = 12;
        private readonly GUIContent caption = new GUIContent();
        private Theme? source;
        private int revision = -1;
        private Font? font;

        internal Theme Theme { get; } = new Theme();

        internal GUIStyle Button { get; private set; } = null!;

        internal GUIStyle Clock { get; private set; } = null!;

        internal GUIStyle Tip { get; private set; } = null!;

        private WindowSkin Painter => Theme.Look(UiScale.Factor).Skin;

        internal void Follow(Theme theme)
        {
            Font shown = GUI.skin.label.font;
            if (source == theme && revision == theme.Revision && font == shown) return;
            Match(theme);
            Button ??= Centred(FontSize, FontStyle.Normal);
            Clock ??= Centred(FontSize, FontStyle.Bold);
            Tip ??= Centred(FontSize - 1, FontStyle.Normal);
            DesktopHost.ApplyText(Button, theme);
            DesktopHost.ApplyText(Clock, theme);
            DesktopHost.ApplyText(Tip, theme);
            (source, revision, font) = (theme, theme.Revision, shown);
        }

        private void Match(Theme theme)
        {
            Theme.Match(theme);
            Theme.Glass = false;
            Theme.Opacity = Mathf.Lerp(LeastOpacity, 1f, theme.Opacity);
            Theme.Glow = 0f;
        }

        private static GUIStyle Centred(int size, FontStyle weight) => new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = size,
            fontStyle = weight,
            wordWrap = false,
            clipping = TextClipping.Overflow,
            padding = new RectOffset(),
            margin = new RectOffset(),
            fixedHeight = 0f
        };

        internal void Frame(Rect area) => Painter.DrawFrame(area, least: 0f);

        internal bool Press(Rect area, string label)
        {
            bool clicked = GUI.Button(area, GUIContent.none, GUIStyle.none);
            if (Event.current.type != EventType.Repaint) return clicked;
            bool over = GUI.enabled && area.Contains(Event.current.mousePosition);
            Painter.DrawControl(area, false, !over ? 0f : GUIUtility.hotControl != 0 ? PressedLight : HoverLight);
            Write(area, label, Button);
            return clicked;
        }

        internal void Write(Rect area, string text, GUIStyle style)
        {
            if (Event.current.type != EventType.Repaint) return;
            caption.text = text;
            style.Draw(area, caption, false, false, false, false);
        }

        internal void Rail(Rect rail, float progress) =>
            Painter.DrawTrack(new Rect(rail.x, rail.center.y - AppRail / 2f, rail.width, AppRail), progress, Theme.Accent);

        internal void Knob(Vector2 centre)
        {
            var knob = new Rect(centre.x - AppKnob / 2f, centre.y - AppKnob / 2f, AppKnob, AppKnob);
            Painter.DrawDisc(knob, Color.white);
            Painter.DrawDisc(new Rect(knob.x + KnobInset, knob.y + KnobInset, AppKnob - KnobInset * 2f, AppKnob - KnobInset * 2f), Theme.Accent);
        }

        public void Dispose() => Theme.Dispose();
    }
}
