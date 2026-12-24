// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.InGame.Feedback;

namespace Zetori.UI.InGame.Interaction
{
    internal sealed class InGamePointer
    {
        public const int Nothing = -1;

        private const float TouchDistance = 0.014f;
        private const float ReleaseDistance = 0.028f;
        private const float HoverDistance = 0.06f;
        private const float BehindLimit = 0.05f;
        private const float EdgeTolerance = 0.012f;
        private const float DoubleTapSeconds = 0.4f;
        private const float SwipeDistance = 0.01f;

        private bool armed = true;
        private bool scrolling;
        private bool clickOnRelease;
        private InGameElementKind targetKind;
        private string targetText = string.Empty;
        private float pressedAt;
        private float previewTappedAt = float.NegativeInfinity;
        private Vector2 draggedFrom;
        private float draggedAt;
        private InGameStrip? strip;
        private float stripPressedX;
        private bool swiped;

        public bool IsLeft { get; }
        public InGamePlane Plane { get; }
        public int Target { get; private set; } = Nothing;
        public int Hovered { get; private set; } = Nothing;
        public bool Scrolling => scrolling;
        public float Reach { get; private set; }
        public Vector2 Cursor { get; private set; }

        public float HoldSeconds { get; set; } = 0.5f;

        public InGamePointer(bool isLeft, InGamePlane plane)
        {
            IsLeft = isLeft;
            Plane = plane;
        }

        public InGamePress Update(Vector3 local, bool blocked, InGameSurface surface, InGameLayout layout, float now)
        {
            var point = new Vector2(local.x, local.y);
            float distance = InGameMetrics.FaceDepth - local.z;
            bool inside = !blocked && layout.Covers(Plane, point, EdgeTolerance) && distance > -BehindLimit;
            Cursor = point;
            Reach = inside && distance <= HoverDistance ? Mathf.Clamp01(1f - (distance - TouchDistance) / (HoverDistance - TouchDistance)) : 0f;
            if (Target != Nothing && !StillTargeted(surface)) Cancel();
            Hovered = !inside || distance > HoverDistance ? Nothing : Target != Nothing ? Target : Hit(surface, layout, point);
            if (!inside || distance > ReleaseDistance)
            {
                InGamePress released = Release(surface);
                armed = !blocked && distance > 0f;
                return released;
            }
            if (scrolling)
            {
                layout.ScrollTo(point.y);
                return InGamePress.None;
            }
            if (Target != Nothing) return Continue(surface, surface[Target], point, now);
            if (!armed || distance > TouchDistance) return InGamePress.None;
            armed = false;
            return Begin(surface, layout, point, now);
        }

        public void Reset()
        {
            Cancel();
            previewTappedAt = float.NegativeInfinity;
            Hovered = Nothing;
            Reach = 0f;
        }

        private bool StillTargeted(InGameSurface surface) =>
            Target < surface.Count && surface[Target].Pressable && surface[Target].Kind == targetKind && surface[Target].Plane == Plane && surface[Target].Text == targetText;

        private InGamePress Begin(InGameSurface surface, InGameLayout layout, Vector2 point, float now)
        {
            if (Plane == InGamePlane.Panel && layout.OnScrollbar(point))
            {
                scrolling = true;
                layout.ScrollTo(point.y);
                return InGamePress.Tap;
            }
            int hit = Hit(surface, layout, point);
            if (hit == Nothing) return InGamePress.None;
            InGameElement element = surface[hit];
            Target = hit;
            targetKind = element.Kind;
            targetText = element.Text;
            pressedAt = now;
            if (element.Strip != null)
            {
                BeginSwipe(element.Strip, point, now);
                return InGamePress.Tap;
            }
            switch (element.Kind)
            {
                case InGameElementKind.Field:
                    surface.QueueFocus(element);
                    break;
                case InGameElementKind.Slider:
                    surface.QueueSlide(element, Fraction(element, point));
                    break;
                case InGameElementKind.Wheel:
                    surface.QueuePick(element, WheelPick(element, point));
                    break;
                case InGameElementKind.Preview:
                    BeginDrag(surface, element, point, now);
                    break;
                case InGameElementKind.Button when element.HasAlternate:
                    clickOnRelease = true;
                    break;
                default:
                    surface.QueueClick(element, IsLeft);
                    break;
            }
            return InGamePress.Tap;
        }

        private InGamePress Continue(InGameSurface surface, InGameElement element, Vector2 point, float now)
        {
            if (strip != null)
            {
                Swipe(strip, point, now);
                return InGamePress.None;
            }
            if (element.Kind == InGameElementKind.Slider)
            {
                surface.QueueSlide(element, Fraction(element, point));
                return InGamePress.None;
            }
            if (element.Kind == InGameElementKind.Wheel)
            {
                surface.QueuePick(element, WheelPick(element, point));
                return InGamePress.None;
            }
            if (element.Kind == InGameElementKind.Preview)
            {
                Drag(surface, element, point);
                return InGamePress.None;
            }
            if (!clickOnRelease || now - pressedAt < HoldSeconds) return InGamePress.None;
            clickOnRelease = false;
            surface.QueueHold(element);
            return InGamePress.Hold;
        }

        private void BeginSwipe(InGameStrip pressed, Vector2 point, float now)
        {
            strip = pressed;
            stripPressedX = point.x;
            swiped = false;
            draggedFrom = point;
            draggedAt = now;
        }

        private void Swipe(InGameStrip pressed, Vector2 point, float now)
        {
            swiped |= Mathf.Abs(point.x - stripPressedX) > SwipeDistance;
            if (swiped) pressed.Drag(point.x - draggedFrom.x, now - draggedAt);
            draggedFrom = point;
            draggedAt = now;
        }

        private void BeginDrag(InGameSurface surface, InGameElement element, Vector2 point, float now)
        {
            if (now - previewTappedAt < DoubleTapSeconds) surface.QueueClick(element, IsLeft);
            previewTappedAt = now;
            draggedFrom = point;
        }

        private void Drag(InGameSurface surface, InGameElement element, Vector2 point)
        {
            Vector2 moved = point - draggedFrom;
            draggedFrom = point;
            if (moved != Vector2.zero) surface.QueueDrag(element, new Vector2(moved.x / element.Size.x, moved.y / element.Size.y));
        }

        private InGamePress Release(InGameSurface surface)
        {
            InGamePress press = InGamePress.None;
            if ((clickOnRelease || (strip != null && !swiped)) && Target != Nothing)
            {
                surface.QueueClick(surface[Target], IsLeft);
                press = InGamePress.Tap;
            }
            Cancel();
            return press;
        }

        private void Cancel()
        {
            Target = Nothing;
            scrolling = false;
            clickOnRelease = false;
            strip?.Release();
            strip = null;
        }

        private int Hit(InGameSurface surface, InGameLayout layout, Vector2 point)
        {
            bool inMenu = Plane == InGamePlane.Panel && layout.MenuContains(point);
            for (int i = 0; i < surface.Count; i++)
            {
                InGameElement element = surface[i];
                if (element.Plane == Plane && (element.Region == InGameRegion.Menu) == inMenu && element.Pressable && element.Contains(point)) return i;
            }
            return Nothing;
        }

        private static Vector2 WheelPick(InGameElement element, Vector2 point) =>
            ColorWheel.HueSaturationAround(point - element.Center, element.WheelRadius);

        private static float Fraction(InGameElement element, Vector2 point) =>
            Mathf.Clamp01((point.x - (element.Center.x - element.Size.x * 0.5f)) / Mathf.Max(element.Size.x, Mathf.Epsilon));
    }
}
