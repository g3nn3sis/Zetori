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
        private const float PanelsOpacity = 0.75f, LeastAppOpacity = 0.45f;
        private const float HoverLight = 0.16f, PressedLight = 0.32f;
        private const float AppRail = 4f, AppKnob = 14f, KnobInset = 4f;
        private const int FontSize = 12;
        private readonly GUIContent caption = new GUIContent();
        private Theme? source;
        private int revision = -1;
        private Font? font;

        internal Theme Theme { get; } = new Theme { Opacity = PanelsOpacity };

        private GUIStyle plain = null!;

        internal GUIStyle Button { get; private set; } = null!;

        internal GUIStyle Clock { get; private set; } = null!;

        internal GUIStyle Tip { get; private set; } = null!;

        private PanelSkin Painter => Theme.Look(UiScale.Factor).Skin;

        internal void Follow(Theme theme)
        {
            Font shown = GUI.skin.label.font;
            if (source == theme && revision == theme.Revision && font == shown) return;
            if (theme.Gloss) MatchApp(theme);
            else MatchPanels(theme);
            plain = new GUIStyle(Theme.Skin.button) { fixedHeight = 0f };
            Button ??= Centred(FontSize, FontStyle.Normal);
            Clock ??= Centred(FontSize, FontStyle.Bold);
            Tip ??= Centred(FontSize - 1, FontStyle.Normal);
            DesktopHost.ApplyText(Button, theme);
            DesktopHost.ApplyText(Clock, theme);
            DesktopHost.ApplyText(Tip, theme);
            (source, revision, font) = (theme, theme.Revision, shown);
        }

        private void MatchApp(Theme theme)
        {
            Theme.Match(theme);
            Theme.Glass = false;
            Theme.Opacity = Mathf.Lerp(LeastAppOpacity, 1f, theme.Opacity);
            Theme.Glow = 0f;
        }

        private void MatchPanels(Theme theme)
        {
            Theme.DropGloss();
            Theme.Opacity = PanelsOpacity;
            Theme.Accent = theme.Accent;
            Theme.Secondary = theme.Secondary;
            Theme.Gradient = theme.Gradient;
            Theme.Animated = theme.Animated;
            Theme.ReducedMotion = theme.ReducedMotion;
            Theme.AnimationSpeed = theme.AnimationSpeed;
            Theme.Background = theme.Background;
            Theme.Button = theme.Button;
            Theme.Field = theme.Field;
            Theme.Text = theme.Text;
            Theme.Glass = theme.Glass;
            Theme.CornerRadius = theme.CornerRadius;
            Theme.ControlRadius = theme.ControlRadius;
            Theme.Border = theme.Border;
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

        internal void Bar(Rect area)
        {
            if (Theme.Gloss) Painter.DrawFrame(area, 0f, 0f, least: 0f);
            else DesktopDecoration.Background(area, Theme.Skin.window);
        }

        internal void Bubble(Rect area)
        {
            if (Theme.Gloss) Painter.DrawFrame(area, 0f, 0f, least: 0f);
            else DesktopDecoration.Background(area, Theme.Skin.box);
        }

        internal bool Press(Rect area, string label)
        {
            bool clicked = GUI.Button(area, GUIContent.none, GUIStyle.none);
            if (Event.current.type != EventType.Repaint) return clicked;
            if (!Theme.Gloss) DesktopDecoration.Background(area, plain);
            else
            {
                bool over = GUI.enabled && area.Contains(Event.current.mousePosition);
                Painter.DrawControl(area, false, !over ? 0f : GUIUtility.hotControl != 0 ? PressedLight : HoverLight);
            }
            Write(area, label, Button);
            return clicked;
        }

        internal void Write(Rect area, string text, GUIStyle style)
        {
            if (Event.current.type != EventType.Repaint) return;
            caption.text = text;
            style.Draw(area, caption, false, false, false, false);
        }

        internal void Rail(Rect rail, float progress)
        {
            if (!Theme.Gloss) Theme.DrawGradient(new Rect(rail.x, rail.y, rail.width * progress, rail.height));
            else Painter.DrawTrack(new Rect(rail.x, rail.center.y - AppRail / 2f, rail.width, AppRail), progress, Theme.Accent);
        }

        internal bool Knob(Vector2 centre)
        {
            if (!Theme.Gloss) return false;
            var knob = new Rect(centre.x - AppKnob / 2f, centre.y - AppKnob / 2f, AppKnob, AppKnob);
            Painter.DrawDisc(knob, Color.white);
            Painter.DrawDisc(new Rect(knob.x + KnobInset, knob.y + KnobInset, AppKnob - KnobInset * 2f, AppKnob - KnobInset * 2f), Theme.Accent);
            return true;
        }

        public void Dispose() => Theme.Dispose();
    }
}
