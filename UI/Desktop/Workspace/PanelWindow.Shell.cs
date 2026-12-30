// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Headers;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const float RestingIcon = 0.72f, RestingRow = 0.86f;
        private const float RowInset = 9, RowIconGap = 9;
        private const float BarThickness = 5, BarRest = 0.22f, BarHeld = 0.5f;
        private const float GlyphShare = 0.42f, BoldShare = 0.92f;
        private const float EaseSeconds = 0.18f;
        private const float WashAlpha = 0.09f, LeastUnfrosted = 0.8f;
        private readonly MeasureCache<(string Text, float Width), string> shortened = new(512);
        private readonly MeasureCache<(string Text, int Size), float> boldWidths = new(256);
        private Font? boldFont;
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

        internal Texture? ScreenPicture { get; private set; }

        internal float RowHeight => Line;

        internal float ItemGap => Gap;

        internal float Room => Width - 2;

        internal float UnitsPerPixel => 1 / Mathf.Max(0.01f, host.Scale);

        internal PanelSkin Painter => skin;

        private void AnimateShell(IWindowShell shell, float dt)
        {
            float time = ReduceMotion ? 1 : Mathf.Min(dt * Style.AnimationSpeed, MaximumStep);
            PanelState own = current;
            flowing = false;
            foreach (PanelState state in shell.States)
            {
                current = state;
                state.Folds.Advance(time);
                flowing |= state.Folds.Moving;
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
            pass++;
            if (Event.current.type == EventType.Layout && (host.CancelTyping || host.FieldFocus.ReleaseRequested)) FinishTyping();
            skin.DrawFrame(new Rect(Vector2.zero, drawnSize), HeaderHeight, 0, pane, least: LeastUnfrosted);
            shell.Draw(this, drawnSize);
        }

        private float Ink(float opacity) => Style.Gloss ? PaneTone.Readable(opacity) : opacity;

        internal void Text(Rect area, string text, bool bold = false, float opacity = 1, int growth = 0, Color? ink = null, bool atRight = false)
        {
            if (Event.current.type != EventType.Repaint || area.width <= 0) return;
            GUIStyle style = atRight ? valueLabel! : bold ? titleStyle! : rowLabel!;
            Color previous = Dim(Ink(opacity));
            Write(area, text, style, Style.FontSize + growth, ink);
            GUI.color = previous;
        }

        internal void About(string text, float opacity)
        {
            float width = Mathf.Min(Width - 2, NoteRoom);
            Rect area = Reserve(TextHeight(text, width, appearance.About!));
            Color previous = Dim(Ink(opacity));
            Write(new Rect(area.x, area.y, width, area.height), text, appearance.About!);
            GUI.color = previous;
        }

        internal string Shortened(string text, float width)
        {
            if (TextWidth(text, appearance.About!) <= width) return text;
            var key = (text, width);
            if (shortened.TryGet(key, out string? known)) return known!;
            int length = text.Length;
            while (length > 1 && TextWidth(text.Substring(0, length).TrimEnd() + "...", appearance.About!) > width) length--;
            string result = text.Substring(0, length).TrimEnd() + "...";
            shortened.Add(key, result);
            return result;
        }

        internal string ShortenedRow(string text, float width, int growth = 0, bool bold = false) =>
            Shortened(text, Mathf.Floor(width * appearance.About!.fontSize / (Style.FontSize + growth) * (bold ? BoldShare : 1)));

        internal void Fitted(Rect area, string text, float opacity = 1) => Caption(area, text, rowLabel!, opacity);

        internal float Measure(string text) => TextWidth(text, flat!);

        internal float MeasureRow(string text) => TextWidth(text, rowLabel!) - rowLabel!.padding.horizontal;

        internal float MeasureBold(string text, int growth)
        {
            GUIStyle strong = appearance.Strong!;
            if (boldFont != strong.font) boldWidths.Clear();
            boldFont = strong.font;
            var key = (text, Style.FontSize + growth);
            if (boldWidths.TryGet(key, out float known)) return known;
            int size = strong.fontSize;
            strong.fontSize = key.Item2;
            measure.text = text;
            float width = Mathf.Ceil(strong.CalcSize(measure).x) - strong.padding.horizontal;
            strong.fontSize = size;
            boldWidths.Add(key, width);
            return width;
        }

        internal float Eased(bool on) => Easing.SmoothStep(Ease(on ? 1 : 0, EaseSeconds));

        internal void Middle(Rect area, string text, bool bold, int growth, float opacity, Color? ink = null)
        {
            if (Event.current.type != EventType.Repaint || area.width <= 0) return;
            Color previous = Dim(Ink(opacity));
            Write(area, text, bold ? appearance.Strong! : centred!, Style.FontSize + growth, ink);
            GUI.color = previous;
        }

        internal void Symbol(Rect area, IconGraphic icon, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            int pixels = SkinMath.Px(area.width, host.Scale);
            Texture2D? texture = host.Glyphs.Texture(icon, pixels, host.Scale);
            if (texture == null) return;
            Settle();
            Color previous = Dim();
            GUI.color *= color;
            GUI.DrawTexture(PixelAligned(new Rect(area.x, area.y, pixels / host.Scale, pixels / host.Scale)), texture);
            GUI.color = previous;
        }

        internal bool Pressed(Rect area, ControlRole role = ControlRole.Button) => Press(area, role);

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

        internal float Lit(Rect area) => Highlight(area) / HoverAlpha;

        internal bool PrimaryButton(Rect area, string caption, bool available = true)
        {
            if (!available || !GUI.enabled) return Activate(area, caption, false);
            bool clicked = Press(area);
            if (Event.current.type != EventType.Repaint) return clicked;
            float level = Lit(area);
            skin.DrawChosen(area, 1);
            skin.DrawWash(area, WashAlpha * level);
            Caption(area, caption, flat!, ink: skin.Contrast(Style.Accent));
            return clicked;
        }

        internal bool PlainButton(Rect area, string caption, bool available = true) => Activate(area, caption, available);

        internal bool QuietButton(Rect area, string caption, Color? ink = null)
        {
            bool clicked = Press(area);
            if (Event.current.type != EventType.Repaint) return clicked;
            float level = Lit(area);
            skin.DrawWash(area, WashAlpha * level);
            Caption(area, caption, flat!, Mathf.Lerp(RestingIcon, 1, level), ink: ink);
            return clicked;
        }

        internal bool Switch(Rect area, bool value)
        {
            bool clicked = Press(area, ControlRole.Other);
            PaintSwitch(area, string.Empty, value);
            return clicked ? !value : value;
        }

        internal float Slider(Rect area, float value, float min, float max) => Slide(area, value, min, max);

        internal int Segmented(Rect area, int selected, IReadOnlyList<string> options) => Segments(area, selected, options);

        internal bool FieldFocused { get; private set; }

        internal string Field(Rect area, string text, int limit, string placeholder, out bool submitted, bool masked = false, float inset = 0)
        {
            string key = Token();
            bool focused = FieldFocused = GUI.GetNameOfFocusedControl() == key;
            Event e = Event.current;
            submitted = focused && e.type == EventType.KeyDown && e.keyCode is KeyCode.Return or KeyCode.KeypadEnter;
            RectOffset padding = flatField!.padding;
            int left = padding.left;
            padding.left = left + (int)inset;
            string result;
            try { result = Entry(area, key, text, limit, masked); }
            finally { padding.left = left; }
            if (result.Length == 0 && !focused) Text(new Rect(area.x + left + inset - rowLabel!.padding.left, area.y, area.width - inset - left, area.height), placeholder, opacity: 0.5f);
            return result;
        }

        internal void Dot(Rect area, Color color, Texture? fur = null, float presence = 1)
        {
            if (Event.current.type != EventType.Repaint || !QuadBatch.Sees(area)) return;
            Settle();
            Color previous = Dim();
            Rect place = PixelAligned(area);
            place.width = place.height = Mathf.Min(place.width, place.height);
            float radius = place.width / 2;
            GUI.DrawTexture(place, fur != null ? fur : Texture2D.whiteTexture, ScaleMode.ScaleAndCrop, true, 0, GUI.color * PanelSkin.WithAlpha(color, presence), 0, radius);
            GUI.DrawTexture(place, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, GUI.color * new Color(1, 1, 1, 0.28f), Mathf.Max(1, area.width * 0.035f), radius);
            GUI.color = previous;
        }

        internal void Photo(Rect area, Texture? picture, float radius, float brightness = 1)
        {
            if (Event.current.type != EventType.Repaint || !QuadBatch.Sees(area)) return;
            Rect place = PixelAligned(area);
            if (picture == null) skin.DrawControl(place, true, 0);
            else
            {
                Settle();
                Color tint = GUI.color * new Color(brightness, brightness, brightness, 1);
                GUI.DrawTexture(place, picture, ScaleMode.ScaleAndCrop, true, 0, tint, 0, radius);
            }
            Color edge = PanelSkin.WithAlpha(Color.white, 0.12f);
            Settle();
            GUI.DrawTexture(place, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, GUI.color * edge, UnitsPerPixel, radius);
        }

        internal void Cutout(Rect frame, Texture picture, Rect source, float aspect)
        {
            if (!QuadBatch.Sees(frame)) return;
            Settle();
            float height = Mathf.Min(frame.width / Mathf.Max(0.01f, aspect), frame.height);
            var size = new Vector2(height * aspect, height);
            GUI.DrawTextureWithTexCoords(new Rect(frame.center - size / 2, size), picture, source);
        }

        internal void KeyCap(Rect area, string key)
        {
            if (Event.current.type != EventType.Repaint) return;
            skin.DrawControl(area, false, 0);
            Caption(area, key, flat!, 0.9f);
        }

        internal void Shade(Rect area, float radius)
        {
            if (Event.current.type != EventType.Repaint) return;
            Settle();
            GUI.DrawTexture(PixelAligned(area), skin.ShadeTexture, ScaleMode.StretchToFill, true, 0, GUI.color, 0, radius);
        }

        internal void Ring(Rect area, Color color, float thickness, float radius)
        {
            if (Event.current.type != EventType.Repaint) return;
            Settle();
            GUI.DrawTexture(PixelAligned(area), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, GUI.color * color, thickness, radius);
        }

        internal bool SidebarRow(Rect area, int? icon, string title, bool chosen, float named)
        {
            bool clicked = Press(area, ControlRole.Option);
            float amount = Eased(chosen);
            if (Event.current.type != EventType.Repaint) return clicked;
            float level = Highlight(area) / HoverAlpha;
            Color ink = PanelSkin.WithAlpha(Style.Text, Mathf.Lerp(RestingRow, 1, Mathf.Max(level, amount)));
            Color previous = Dim();
            skin.DrawWash(area, WashAlpha * level * (1 - amount));
            float x = Mathf.Lerp(area.center.x - IconSize / 2, area.x + RowInset, named);
            if (icon is { } symbol) DrawRowIcon(symbol, new Rect(x, area.center.y - IconSize / 2, IconSize, IconSize), Color.Lerp(ink, Style.Accent, amount));
            if (named > 0)
            {
                GUI.color *= new Color(1, 1, 1, named);
                float start = x + IconSize + RowIconGap;
                Write(new Rect(start, area.y, area.xMax - start - 2, area.height), title, rowLabel!, ink: ink);
            }
            GUI.color = previous;
            if (named < 1 && Over(area)) Tip = title;
            return clicked;
        }

        private void DrawRowIcon(int symbol, Rect area, Color color) => skin.DrawIcon(symbol, area, color, color);

        internal void Icon(int symbol, Rect area, Color color)
        {
            Color previous = Dim();
            DrawRowIcon(symbol, area, color);
            GUI.color = previous;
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
            if (offset > 0.5f) ScrollFade(new Rect(view.x, view.y, view.width, length), true, color);
            if (offset < extent - view.height - 0.5f) ScrollFade(new Rect(view.x, view.yMax - length, view.width, length), false, color);
        }

        private void ScrollFade(Rect strip, bool atTop, Color color)
        {
            if (pane != null) skin.DrawFrostFade(strip, atTop, pane, drawnSize);
            skin.DrawFade(strip, atTop, color);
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

        internal float Card(PanelState state, Rect area, float bleed, Action<IPanelSurface> draw, string title)
        {
            var saved = (current, columnWidth, buttonNumber, sequence, switchNumber, rowNumber, pointerInside, GUI.enabled, GUI.color);
            Settle();
            pointerInside = Over(new Rect(area.x - bleed, area.y, area.width + bleed * 2, area.height));
            (current, columnWidth) = (state, area.width);
            buttonNumber = sequence = switchNumber = rowNumber = 0;
            row = null;
            currentFold = null;
            float height = 0;
            GUILayout.BeginArea(new Rect(area.x - bleed, area.y, area.width + bleed * 2, area.height));
            GUILayout.BeginHorizontal();
            GUILayout.Space(bleed);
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
                GUILayout.Space(bleed);
                GUILayout.EndHorizontal();
                Settle();
                GUILayout.EndArea();
                (current, columnWidth, buttonNumber, sequence, switchNumber, rowNumber, pointerInside, GUI.enabled, GUI.color) = saved;
            }
            return height;
        }
    }
}
