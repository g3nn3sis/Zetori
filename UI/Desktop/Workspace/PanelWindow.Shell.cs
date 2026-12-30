// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Headers;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const float RestingIcon = 0.72f, RestingRow = 0.86f;
        private const float RowInset = 9, RowIconGap = 9, RowDot = 6;
        private const float BarThickness = 5, BarRest = 0.22f, BarHeld = 0.5f;
        private const float GlyphShare = 0.42f;
        private const float WashAlpha = 0.09f;
        private float? columnWidth;
        private bool outsideView;
        private float barHeld;

        internal IWindowShell? Shell { get; set; }

        internal string? Tip
        {
            set
            {
                if (value != null && GUI.enabled && Event.current.type == EventType.Repaint) host.Tooltip?.Invoke(value, false);
            }
        }

        internal float RowHeight => Line;

        internal float UnitsPerPixel => 1 / Mathf.Max(0.01f, host.Scale);

        internal PanelSkin Painter => skin;

        private void AnimateShell(IWindowShell shell, float dt)
        {
            float time = ReduceMotion ? 1 : Mathf.Min(dt * Style.AnimationSpeed, MaximumStep);
            PanelState own = current;
            foreach (PanelState state in shell.States)
            {
                current = state;
                state.Folds.Advance(time);
                AdvanceChoices(time);
            }
            current = own;
            rect = shell.Place(Screen.width / host.Scale, Screen.height / host.Scale);
            opened = true;
            if (Pointer.Pressed) host.FieldFocus.Press(Time.frameCount);
        }

        private void DrawShell(IWindowShell shell)
        {
            buttonNumber = sequence = switchNumber = rowNumber = 0;
            if (Event.current.type == EventType.Layout && (host.CancelTyping || host.FieldFocus.ReleaseRequested)) FinishTyping();
            skin.DrawFrame(new Rect(Vector2.zero, drawnSize), HeaderHeight, 0, pane);
            shell.Draw(this, drawnSize);
        }

        internal void Text(Rect area, string text, bool bold = false, float opacity = 1, int growth = 0, Color? ink = null, bool atRight = false)
        {
            if (Event.current.type != EventType.Repaint || area.width <= 0) return;
            GUIStyle style = atRight ? valueLabel! : bold ? titleStyle! : rowLabel!;
            Color previous = Dim(opacity);
            Write(area, text, style, Style.FontSize + growth, ink);
            GUI.color = previous;
        }

        internal void Symbol(Rect area, IconGraphic icon, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            int pixels = SkinMath.Px(area.width, host.Scale);
            Texture2D? texture = host.Glyphs.Texture(icon, pixels, host.Scale);
            if (texture == null) return;
            Settle();
            Color previous = PanelSkin.Tint(color);
            GUI.DrawTexture(PixelAligned(new Rect(area.x, area.y, pixels / host.Scale, pixels / host.Scale)), texture);
            GUI.color = previous;
        }

        internal void Chevron(Vector2 center, float openness, bool lit)
        {
            Color previous = Dim(lit ? 1 : 0.5f);
            PaintArrow(center, openness, false);
            GUI.color = previous;
        }

        internal bool Pressed(Rect area, ControlRole role = ControlRole.Button) => Press(area, role);

        internal bool ShellButton(Rect area, string caption) => Activate(area, caption);

        internal bool GlyphButton(Rect area, HeaderAction action, bool active, string tip)
        {
            bool clicked = Press(area);
            if (Event.current.type != EventType.Repaint) return clicked;
            float level = Highlight(area) / HoverAlpha;
            skin.DrawWash(area, WashAlpha * level);
            if (host.Glyphs.For(action, active) is { } icon)
            {
                float side = area.height * GlyphShare;
                Symbol(new Rect(area.center.x - side / 2, area.center.y - side / 2, side, side), icon, PanelSkin.WithAlpha(Style.Text, Mathf.Lerp(RestingIcon, 1, level)));
            }
            if (Over(area)) Tip = tip;
            return clicked;
        }

        internal bool SidebarRow(Rect area, int? icon, string title, bool chosen, bool marked, bool named)
        {
            bool clicked = Press(area, ControlRole.Option);
            float amount = Ease(chosen ? 1 : 0, SwitchSlideSeconds);
            if (Event.current.type != EventType.Repaint) return clicked;
            float level = Highlight(area) / HoverAlpha;
            Color ink = Color.Lerp(PanelSkin.WithAlpha(Style.Text, Mathf.Lerp(RestingRow, 1, level)), skin.Contrast(Style.Accent), amount);
            Color previous = Dim();
            using (skin.Together())
            {
                skin.DrawWash(area, WashAlpha * level * (1 - amount));
                skin.DrawChosen(area, amount);
                float x = named ? area.x + RowInset : area.center.x - IconSize / 2;
                if (icon is { } symbol) skin.DrawIcon(symbol, new Rect(x, area.center.y - IconSize / 2, IconSize, IconSize), ink, ink);
                if (marked) skin.DrawDisc(new Rect(area.xMax - RowDot * 1.7f, named ? area.center.y - RowDot / 2 : area.y + RowDot / 2, RowDot, RowDot), amount > 0.5f ? ink : Style.Accent);
                if (named)
                {
                    float start = x + IconSize + RowIconGap - rowLabel!.padding.left;
                    var caption = new Rect(start, area.y, area.xMax - start - (marked ? RowDot * 2 : 2), area.height);
                    Write(caption, title, rowLabel, Fit(title, caption.width, rowLabel), ink);
                }
            }
            GUI.color = previous;
            if (!named && Over(area)) Tip = title;
            return clicked;
        }

        internal float BeginView(Rect view, float offset)
        {
            Settle();
            outsideView = pointerInside;
            pointerInside = Over(view);
            float aligned = Mathf.Round(offset * host.Scale) / host.Scale;
            GUI.BeginClip(view, new Vector2(0, -aligned), Vector2.zero, false);
            return aligned;
        }

        internal void EndView()
        {
            Settle();
            GUI.EndClip();
            pointerInside = outsideView;
        }

        internal void ScrollFades(Rect view, float offset, float extent, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            float length = Mathf.Min(PanelSkin.FadeLength * 1.6f, view.height / 2);
            if (offset > 0.5f) skin.DrawFade(new Rect(view.x, view.y, view.width, length), true, color);
            if (offset < extent - view.height - 0.5f) skin.DrawFade(new Rect(view.x, view.yMax - length, view.width, length), false, color);
        }

        internal float? ScrollBar(Rect track, float offset, float shown, float extent)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            if (extent <= shown + 0.5f) return null;
            float length = Mathf.Max(24, track.height * shown / extent), room = Mathf.Max(1, track.height - length), most = extent - shown;
            var thumb = new Rect(track.x, track.y + room * Mathf.Clamp01(offset / most), track.width, length);
            Event e = Event.current;
            bool holding = GUIUtility.hotControl == control;
            float? moved = null;
            switch (e.GetTypeForControl(control))
            {
                case EventType.MouseDown when GUI.enabled && e.button == 0 && Over(track):
                    GUIUtility.hotControl = control;
                    barHeld = thumb.Contains(e.mousePosition) ? e.mousePosition.y - thumb.y : length / 2;
                    moved = Along(e.mousePosition.y);
                    e.Use();
                    break;
                case EventType.MouseDrag when holding:
                    moved = Along(e.mousePosition.y);
                    e.Use();
                    break;
                case EventType.MouseUp when holding:
                    GUIUtility.hotControl = 0;
                    e.Use();
                    break;
                case EventType.Repaint:
                    float strength = holding || GUI.enabled && Over(track) ? BarHeld : BarRest;
                    skin.DrawBead(new Rect(track.center.x - BarThickness / 2, thumb.y, BarThickness, length), PanelSkin.WithAlpha(Style.Text, strength));
                    break;
            }
            return moved;
            float Along(float y) => Mathf.Clamp01((y - barHeld - track.y) / room) * most;
        }

        internal float Card(PanelState state, Rect area, Action<IPanelSurface> draw, string title)
        {
            var saved = (current, columnWidth, buttonNumber, sequence, switchNumber, rowNumber, pointerInside, GUI.enabled, GUI.color);
            Settle();
            pointerInside = Over(area);
            (current, columnWidth) = (state, area.width);
            buttonNumber = sequence = switchNumber = rowNumber = 0;
            row = null;
            currentFold = null;
            float height = 0;
            GUILayout.BeginArea(area);
            try
            {
                GUILayout.BeginVertical(LayoutOptions.FitContent);
                try { draw(this); }
                catch (Exception error) when (error is not ExitGUIException && host.Error != null) { host.Error(title, error); }
                finally { GUILayout.EndVertical(); }
                if (Event.current.type == EventType.Repaint) height = Mathf.Ceil(GUILayoutUtility.GetLastRect().height);
            }
            finally
            {
                Settle();
                GUILayout.EndArea();
                (current, columnWidth, buttonNumber, sequence, switchNumber, rowNumber, pointerInside, GUI.enabled, GUI.color) = saved;
            }
            return height;
        }
    }
}
