// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.InGame.Feedback;
using UnityEngine;
using Zetori.GameCamera.Vr.Preview;
using Zetori.UI.InGame.Visuals;

namespace Zetori.UI.InGame
{
    internal sealed class InGameLayout
    {
        private const float ScrollbarReach = 0.006f;
        private const float CullTolerance = 0.0005f;
        private const float LeastStripScale = 0.3f;

        private readonly InGameScrollGlide glide = new InGameScrollGlide();

        public InGameFrame Frame { get; private set; }
        public float BodyTop { get; private set; }
        public float BodyBottom { get; private set; }
        public float ContentHeight { get; private set; }
        public bool HasMenu { get; private set; }
        public Vector2 MenuCenter { get; private set; }
        public Vector2 MenuSize { get; private set; }
        public bool HasKeyboard { get; private set; }
        public float KeyboardHeight { get; private set; }

        public float Scroll => glide.Value;
        public float ViewportHeight => BodyTop - BodyBottom;
        public bool Scrollable => ContentHeight > ViewportHeight + CullTolerance;
        public float TrackX => Frame.Right - InGameMetrics.ScrollbarWidth * 0.5f;
        public float ThumbHeight => Mathf.Max(InGameMetrics.MinimumThumbHeight, ViewportHeight * ViewportHeight / Mathf.Max(ContentHeight, ViewportHeight));
        public float ThumbCenterY => BodyTop - ThumbHeight * 0.5f - (ViewportHeight - ThumbHeight) * ScrollFraction;

        private float MaximumScroll => Mathf.Max(0f, ContentHeight - ViewportHeight);
        private float ScrollFraction => MaximumScroll > 0f ? glide.Target / MaximumScroll : 0f;

        public void ResetScroll() => glide.Reset();

        public bool OnScrollbar(Vector2 point) =>
            Scrollable
            && Mathf.Abs(point.x - TrackX) <= InGameMetrics.ScrollbarWidth * 0.5f + ScrollbarReach
            && point.y <= BodyTop && point.y >= BodyBottom;

        public bool Covers(InGamePlane plane, Vector2 point, float tolerance)
        {
            if (plane == InGamePlane.Panel)
                return Mathf.Abs(point.x) <= Frame.FaceHalfWidth + tolerance && Mathf.Abs(point.y) <= Frame.FaceHalfHeight + tolerance;
            return HasKeyboard && Mathf.Abs(point.x) <= InGameMetrics.FaceHalfWidth + tolerance
                && point.y <= tolerance && point.y >= -KeyboardHeight - tolerance;
        }

        public void OfferToPreview(Transform panel, Transform keyboard)
        {
            VrPreview.Offer(PreviewTarget.On(panel, new Vector3(0f, 0f, InGameMetrics.FaceDepth), new Vector2(Frame.FaceHalfWidth, Frame.FaceHalfHeight)));
            if (HasKeyboard) VrPreview.Offer(PreviewTarget.On(keyboard, new Vector3(0f, -KeyboardHeight * 0.5f, InGameMetrics.FaceDepth), new Vector2(InGameMetrics.FaceHalfWidth, KeyboardHeight * 0.5f)));
        }

        public bool MenuContains(Vector2 point) =>
            HasMenu && Mathf.Abs(point.x - MenuCenter.x) <= MenuSize.x * 0.5f && Mathf.Abs(point.y - MenuCenter.y) <= MenuSize.y * 0.5f;

        public void ScrollTo(float pointerY)
        {
            float travel = ViewportHeight - ThumbHeight;
            if (travel <= 0f) return;
            float fraction = Mathf.Clamp01((BodyTop - ThumbHeight * 0.5f - pointerY) / travel);
            glide.Aim(fraction * MaximumScroll);
        }

        public void Arrange(InGameSurface surface, float deltaTime)
        {
            Frame = surface.Frame;
            float headerHeight = Place(surface, InGameRegion.Header, Frame.Left, Frame.Right, Frame.Top);
            float footerHeight = Place(surface, InGameRegion.Footer, Frame.Left, Frame.Right, 0f);
            float lowerEdge = Frame.Bottom + footerHeight;
            Place(surface, InGameRegion.Footer, Frame.Left, Frame.Right, lowerEdge);
            ArrangeKeyboard(surface);
            BodyTop = Frame.Top - headerHeight - InGameMetrics.RegionGap;
            BodyBottom = lowerEdge + InGameMetrics.RegionGap;
            Place(surface, InGameRegion.Side, Frame.Left, Frame.Left + surface.SideWidth, BodyTop);
            float bodyLeft = surface.HasSide ? Frame.Left + surface.SideWidth + InGameMetrics.SideGap : Frame.Left;
            ContentHeight = Place(surface, InGameRegion.Body, bodyLeft, Frame.Right, 0f);
            float bodyRight = Scrollable ? Frame.Right - InGameMetrics.ScrollbarWidth - InGameMetrics.ScrollbarGap : Frame.Right;
            glide.SetAside(surface.DrewConfirmation);
            glide.Step(deltaTime, MaximumScroll);
            for (int i = 0; i < surface.Strips.Count; i++) surface.Strips[i].Step(bodyRight - bodyLeft, deltaTime);
            Place(surface, InGameRegion.Body, bodyLeft, bodyRight, BodyTop + Scroll);
            if (KeepEditedFieldInView(surface)) Place(surface, InGameRegion.Body, bodyLeft, bodyRight, BodyTop + Scroll);
            ClipBody(surface);
            PlaceMenu(surface, bodyLeft, bodyRight);
        }

        private void ArrangeKeyboard(InGameSurface surface)
        {
            float keys = Place(surface, InGameRegion.Keyboard, InGameMetrics.Left, InGameMetrics.Right, -InGameMetrics.KeyboardInset);
            HasKeyboard = keys > 0f;
            KeyboardHeight = HasKeyboard ? keys + InGameMetrics.KeyboardInset * 2f : 0f;
        }

        private void PlaceMenu(InGameSurface surface, float bodyLeft, float right)
        {
            HasMenu = false;
            if (!surface.HasMenu) return;
            InGameElement anchor = surface[surface.MenuAnchor];
            if (!anchor.Visible || surface.MenuEnd <= surface.MenuFirst) return;
            float width = Mathf.Max(anchor.Size.x, InGameMetrics.MenuMinimumWidth);
            float left = Mathf.Clamp(anchor.Center.x - anchor.Size.x * 0.5f, bodyLeft, right - width);
            float height = MenuHeight(surface);
            float anchorHalf = anchor.Size.y * 0.5f;
            float top = anchor.Center.y - anchorHalf - InGameMetrics.MenuGap;
            if (top - height < Frame.Bottom) top = Mathf.Min(Frame.Top, anchor.Center.y + anchorHalf + InGameMetrics.MenuGap + height);
            MenuCenter = new Vector2(left + width * 0.5f, top - height * 0.5f);
            MenuSize = new Vector2(width, height);
            HasMenu = true;
            float itemWidth = width - InGameMetrics.MenuPadding * 2f;
            float y = top - InGameMetrics.MenuPadding;
            for (int i = surface.MenuFirst; i < surface.MenuEnd; i++)
            {
                InGameElement item = surface[i];
                item.Center = new Vector2(MenuCenter.x, y - item.Height * 0.5f);
                item.Size = new Vector2(itemWidth, item.Height);
                item.Visible = item.Kind != InGameElementKind.Spacer;
                y -= item.Height + InGameMetrics.RowGap;
            }
        }

        private static float MenuHeight(InGameSurface surface)
        {
            float height = InGameMetrics.MenuPadding * 2f - InGameMetrics.RowGap;
            for (int i = surface.MenuFirst; i < surface.MenuEnd; i++) height += surface[i].Height + InGameMetrics.RowGap;
            return height;
        }

        private bool KeepEditedFieldInView(InGameSurface surface)
        {
            if (!surface.Editing || surface.EditingIndex >= surface.Count) return false;
            InGameElement field = surface[surface.EditingIndex];
            float top = field.Center.y + field.Size.y * 0.5f;
            float bottom = field.Center.y - field.Size.y * 0.5f;
            float shift = bottom < BodyBottom ? BodyBottom - bottom : top > BodyTop ? BodyTop - top : 0f;
            if (Mathf.Approximately(shift, 0f)) return false;
            glide.Snap(Mathf.Clamp(glide.Value + shift, 0f, MaximumScroll));
            return true;
        }

        private void ClipBody(InGameSurface surface)
        {
            var viewport = new InGameClip(BodyBottom, BodyTop);
            for (int i = 0; i < surface.Count; i++)
            {
                InGameElement element = surface[i];
                if (element.Region != InGameRegion.Body || !element.Visible) continue;
                element.Clip = viewport;
                element.Visible = !viewport.Misses(element.Center.y, element.Size.y);
            }
        }

        private static float Place(InGameSurface surface, InGameRegion region, float left, float right, float top)
        {
            float y = top;
            bool placedRow = false;
            int count = surface.Count;
            int start = 0;
            while (start < count)
            {
                InGameElement first = surface[start];
                if (first.Region != region)
                {
                    start++;
                    continue;
                }
                int end = RowEnd(surface, start, out int members, out float totalWeight, out float rowHeight);
                if (placedRow) y -= InGameMetrics.RowGap;
                placedRow = true;
                if (first.Strip != null) PlaceStrip(surface, start, end, first.Strip, left, y);
                else PlaceRow(surface, start, end, members, left, right, y - rowHeight * 0.5f, totalWeight);
                y -= rowHeight;
                start = end;
            }
            return top - y;
        }

        private static int RowEnd(InGameSurface surface, int start, out int members, out float totalWeight, out float rowHeight)
        {
            InGameElement first = surface[start];
            members = 1;
            totalWeight = first.Weight;
            rowHeight = first.Strip?.Height ?? first.Height;
            int end = start + 1;
            while (end < surface.Count)
            {
                InGameElement next = surface[end];
                if (next.Region != InGameRegion.Menu)
                {
                    if (next.Region != first.Region || next.Group != first.Group) break;
                    members++;
                    totalWeight += next.Weight;
                    rowHeight = Mathf.Max(rowHeight, next.Height);
                }
                end++;
            }
            return end;
        }

        private static void PlaceStrip(InGameSurface surface, int start, int end, InGameStrip strip, float left, float top)
        {
            for (int i = start; i < end; i++)
            {
                InGameElement element = surface[i];
                if (element.Strip != strip) continue;
                float scale = strip.ScaleOf(element.StripSlot);
                element.Center = new Vector2(left + strip.AcrossOf(element.StripSlot), top - strip.DownOf(element.StripSlot));
                element.Size = new Vector2(strip.ColumnWidth, strip.RowHeight) * scale;
                element.Visible = scale > LeastStripScale;
            }
        }

        private static void PlaceRow(InGameSurface surface, int start, int end, int members, float left, float right, float centerY, float totalWeight)
        {
            InGameRegion region = surface[start].Region;
            float available = right - left - InGameMetrics.ColumnGap * (members - 1);
            float x = left;
            for (int i = start; i < end; i++)
            {
                InGameElement element = surface[i];
                if (element.Region != region) continue;
                float width = totalWeight > 0f ? available * element.Weight / totalWeight : 0f;
                element.Center = new Vector2(x + width * 0.5f, centerY);
                element.Size = new Vector2(width, element.Height);
                element.Visible = element.Kind != InGameElementKind.Spacer;
                x += width + InGameMetrics.ColumnGap;
            }
        }
    }
}
