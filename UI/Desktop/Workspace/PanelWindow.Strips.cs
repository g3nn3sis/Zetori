// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const float LeastCellScale = 0.05f;
        private const float HoverGrowth = 0.045f;
        private const float PressShrink = 0.06f;
        private const float TileInset = 4;
        private const float TileRuleHeight = 2;
        private const float TileRuleInset = 8;
        private const float TileRuleRest = 0.35f;
        private const float TilePictureZoom = 0.05f;
        private const float TileMark = 13;
        private const int LongestTileLine = 10;
        private const int LongestNoticeLine = 40;
        private const int TileLines = 2;
        private const float TileLineSpacing = 3;
        private const float TabIconInset = 6;
        private const float TabIconGap = 1;
        private const float PagerWidth = 26;
        private const float PagerGap = 6;
        private const float PhotoRing = 4, PhotoCaption = 22;
        private static readonly MeasureCache<string, string> tileNames = new(1024);
        private readonly Dictionary<SwipeStrip, StripView> stripViews = new();
        private StripView? drawnStrip;

        internal Rect? StripCell => drawnStrip != null ? last : null;

        public void BeginStrip(SwipeStrip shown)
        {
            if (!stripViews.TryGetValue(shown, out StripView view)) stripViews.Add(shown, view = new StripView(shown));
            drawnStrip = view;
            view.Begin(Reserve(shown.Height), GUIUtility.GetControlID(FocusType.Passive));
            shown.Begin();
        }

        public void EndStrip()
        {
            StripView view = drawnStrip!;
            drawnStrip = null;
            PaintPictures(view);
            view.Steer(Over(view.Area), Pointer.Held, ReduceMotion ? 1 : ControlDelta);
        }

        public void Tab(string title, int icon, bool selected, Action onClick)
        {
            StripView view = drawnStrip!;
            int slot = view.Strip.Take();
            float scale = view.Strip.ScaleOf(slot);
            Rect area = view.Place(slot, scale);
            if (scale > LeastCellScale && Event.current.type == EventType.Repaint) PaintTab(view, slot, area, scale, title, icon, selected);
            if (Touched(view, slot, area)) onClick();
        }

        public void Tile(string name, bool selected, Thumbnail thumbnail, Action select, bool enabled)
        {
            StripView view = drawnStrip!;
            int slot = view.Strip.Take();
            float scale = view.Strip.ScaleOf(slot);
            Rect area = view.Place(slot, scale);
            bool before = GUI.enabled;
            GUI.enabled &= enabled;
            bool chosen;
            try
            {
                if (scale > LeastCellScale && Event.current.type == EventType.Repaint) PaintTile(view, slot, area, scale, name, selected, thumbnail);
                chosen = Touched(view, slot, area);
            }
            finally { GUI.enabled = before; }
            if (chosen) select();
        }

        internal void BeginPhotographs(SwipeStrip shown)
        {
            BeginStrip(shown);
            drawnStrip!.Wheeled = false;
        }

        internal bool Photograph(string name, bool selected, Thumbnail thumbnail, string group)
        {
            StripView view = drawnStrip!;
            int slot = view.Strip.Take();
            float scale = view.Strip.ScaleOf(slot);
            Rect area = view.Place(slot, scale);
            if (scale > LeastCellScale && Event.current.type == EventType.Repaint) PaintPhotograph(view, slot, area, scale, name, selected, thumbnail, group);
            return Touched(view, slot, area);
        }

        private void PaintPhotograph(StripView view, int slot, Rect area, float scale, string name, bool selected, Thumbnail thumbnail, string group)
        {
            ElementFeedback state = React(view, slot, ref area, name.GetHashCode(), selected);
            Color previous = Dim(scale);
            float ring = PhotoRing * scale, corner = Mathf.Min(Style.CornerRadius, 10) * scale;
            var picture = new Rect(area.x, area.y + ring, area.width, area.height - ring * 2 - PhotoCaption * scale);
            Photo(picture, thumbnail(out Texture image, out _, out _) ? image : null, corner, Mathf.Lerp(0.94f, 1.08f, state.Hover));
            if (selected) AimMark(group, name.GetHashCode(), Around(picture, 3));
            Fitted(new Rect(picture.x + 1, picture.yMax + 3 * scale, picture.width, PhotoCaption * scale), name, Mathf.Lerp(0.8f, 1, Mathf.Max(state.Hover, state.Active)));
            GUI.color = previous;
        }

        public void StripScroller(SwipeStrip scrolled)
        {
            Rect area = Reserve(Line);
            bool before = GUI.enabled;
            GUI.enabled &= scrolled.Scrollable;
            try
            {
                float shown = scrolled.Fraction;
                if (Activate(new Rect(area.x, area.y, PagerWidth, area.height), "<", shown > 0)) scrolled.Page(-1);
                float reach = PagerWidth + PagerGap;
                float moved = Slide(new Rect(area.x + reach, area.center.y - TrackHeight / 2, area.width - reach * 2, TrackHeight), shown, 0, 1);
                if (moved != shown) scrolled.Seek(moved);
                if (Activate(new Rect(area.xMax - PagerWidth, area.y, PagerWidth, area.height), ">", shown < 1)) scrolled.Page(1);
            }
            finally { GUI.enabled = before; }
        }

        internal void OutlineLast()
        {
            if (Event.current.type != EventType.Repaint || last.width <= TileInset * 2) return;
            skin.DrawControlGlow(last, 1);
            Outline(last);
        }

        internal void Notice(string text, float height)
        {
            Rect area = Reserve(height);
            if (Event.current.type != EventType.Repaint) return;
            Color previous = Dim(0.6f);
            skin.DrawControl(area, true, 0);
            GUI.color = previous;
            Caption(area, TwoLines.Split(text, LongestNoticeLine), centred!, 0.8f);
        }

        private bool Touched(StripView view, int slot, Rect area)
        {
            last = area;
            bool chosen = Navigation.Take(area, host.Typing, out _);
            if (Navigation.Followed) view.Strip.Reveal(slot);
            Event input = Event.current;
            if (!GUI.enabled || view.Swiping || !Over(view.Area) || !area.Contains(input.mousePosition)) return chosen;
            if (input.type != EventType.MouseDown) return chosen || view.Clicked(slot);
            if (input.button == 0) view.Press(slot);
            if (input.button != 1) return chosen;
            input.Use();
            return true;
        }

        private ElementFeedback React(StripView view, int slot, ref Rect area, int kind, bool selected)
        {
            ElementFeedback state = view.Feedback.For(slot, kind);
            bool over = GUI.enabled && !view.Swiping && Over(view.Area) && area.Contains(Event.current.mousePosition);
            state.Step(ControlDelta, over ? 1 : 0, over && view.Pressing(slot), selected);
            if (ReduceMotion) return state;
            float growth = HoverGrowth * state.Hover - PressShrink * state.Press;
            area = Shrunk(area, -growth * 0.5f * Mathf.Min(area.width, area.height));
            return state;
        }

        private static bool Settled(ElementFeedback state, float scale) =>
            scale >= 1 && state.Hover <= 0.001f && Mathf.Abs(state.Press) <= 0.001f && state.Active is <= 0.001f or >= 0.999f;

        private void PaintTab(StripView view, int slot, Rect area, float scale, string title, int icon, bool selected)
        {
            ElementFeedback state = React(view, slot, ref area, title.GetHashCode(), selected);
            Color accent = Accent(area.center.x / drawnSize.x);
            Color ink = state.Active <= 0.5f ? Style.Text : PanelSkin.NeedsDarkInk(Color.white, accent) ? PanelSkin.DarkInk : Color.white;
            Color previous = Dim(scale);
            skin.Moving = !Settled(state, scale);
            using (skin.Together())
            {
                skin.DrawControlGlow(area, Mathf.Max(state.Hover, state.Active * 0.6f));
                skin.DrawControl(area, false, HoverAlpha * state.Hover);
                if (state.Active > 0.01f) skin.DrawPill(Shrunk(area, 2), PanelSkin.WithAlpha(accent, state.Active));
                float side = PanelSkin.IconSize * scale;
                var place = new Rect(area.x + TabIconInset * scale, area.center.y - side / 2, side, side);
                skin.DrawIcon(IconSlot((IconGlyph)icon), place, ink, ink);
                float start = place.xMax + (Style.Gloss ? TabIconGap + RowBleed : TabIconGap) * scale;
                GUI.color = previous;
                float room = view.Strip.ColumnWidth - PanelSkin.IconSize - TabIconInset - TabIconGap - TileInset;
                Caption(new Rect(start, area.y, area.xMax - TileInset - start, area.height), title, rowLabel!, scale, Scaled(title, room, rowLabel!, scale), ink);
            }
            skin.Moving = false;
        }

        private void PaintTile(StripView view, int slot, Rect area, float scale, string name, bool selected, Thumbnail thumbnail)
        {
            ElementFeedback state = React(view, slot, ref area, name.GetHashCode(), selected);
            Color accent = Accent(area.center.x / drawnSize.x);
            float captionHeight = (PanelMetrics.Font(Style.FontSize, Style.Compact) + TileLineSpacing) * TileLines;
            float ruleSpace = TileRuleHeight + TileInset;
            Color previous = Dim(scale);
            Color tint = GUI.color;
            skin.Moving = !Settled(state, scale);
            using (skin.Together())
            {
                skin.DrawControlGlow(area, Mathf.Max(state.Engaged, state.Active * 0.7f));
                skin.DrawControl(area, false, Mathf.Max(HoverAlpha * state.Engaged, PressedAlpha * state.Active));
                skin.DrawControlSheen(area, Mathf.Lerp(SheenRestAlpha, SheenHoverAlpha, state.Engaged));
                float rule = Mathf.Lerp(TileRuleRest, 1, Mathf.Max(state.Engaged, state.Active));
                skin.DrawPill(new Rect(area.x + TileRuleInset * scale, area.yMax - (TileRuleHeight + 3) * scale, area.width - TileRuleInset * 2 * scale, TileRuleHeight), PanelSkin.WithAlpha(accent, rule));
            }
            skin.Moving = false;
            GUI.color = previous;
            var caption = new Rect(area.x + TileInset, area.yMax - (captionHeight + ruleSpace) * scale, area.width - TileInset * 2, captionHeight * scale);
            string label = TileName(name);
            Caption(caption, label, centred!, scale, Scaled(label, view.Strip.ColumnWidth - TileInset * 2, centred!, scale));
            var frame = Rect.MinMaxRect(area.x + TileInset * scale, area.y + TileInset * scale, area.xMax - TileInset * scale, caption.y);
            if (frame.width > 1 && frame.height > 1 && thumbnail(out Texture image, out Rect source, out float aspect))
            {
                float height = Mathf.Min(frame.width / aspect, frame.height) * (1 - TilePictureZoom * (1 - state.Hover));
                var size = new Vector2(height * aspect, height);
                view.Pictures.Add(new StripPicture(image, new Rect(frame.center - size * 0.5f, size), source, tint));
            }
            if (state.Active <= 0.02f) return;
            float mark = TileMark * scale * (ReduceMotion ? 1 : Mathf.Max(0, state.Active - state.Press));
            var corner = new Vector2(area.xMax - TileMark * 0.75f * scale, area.y + TileMark * 0.75f * scale);
            view.Marks.Add(new StripMark(new Rect(corner.x - mark / 2, corner.y - mark / 2, mark, mark), accent, tint));
        }

        private void PaintPictures(StripView view)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            if (view.Pictures.Count > 0) Settle();
            foreach (StripPicture picture in view.Pictures)
            {
                GUI.color = picture.Tint;
                GUI.DrawTextureWithTexCoords(picture.Area, picture.Image, picture.Source);
            }
            foreach (StripMark mark in view.Marks)
            {
                GUI.color = mark.Tint;
                skin.DrawMark(mark.Area, true, mark.Color);
            }
            GUI.color = previous;
            view.Pictures.Clear();
            view.Marks.Clear();
        }

        private int Scaled(string caption, float width, GUIStyle style, float scale)
        {
            float natural = style.fontSize * width / Mathf.Max(1, TextWidth(caption, style));
            return Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(Fit(caption, width, style), natural) * scale));
        }

        private static string TileName(string name)
        {
            if (tileNames.TryGet(name, out string known)) return known;
            string split = TwoLines.Split(name, LongestTileLine);
            tileNames.Add(name, split);
            return split;
        }

        private static int IconSlot(IconGlyph glyph) => IconLibrary.Graphic(glyph) is { } graphic ? PanelIcons.Register(graphic) : int.MaxValue;
    }
}
