// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class StripView
    {
        private const int Nowhere = -1;
        private const float SwipeDistance = 6f;
        private float pressedAt;
        private float pointerAt;
        private float moved;
        private int pressed = Nowhere;
        private int control;
        private bool swiped;
        private bool clicking;

        internal StripView(SwipeStrip strip) => Strip = strip;

        internal SwipeStrip Strip { get; }

        internal FeedbackBank Feedback { get; } = new FeedbackBank();

        internal List<StripPicture> Pictures { get; } = new List<StripPicture>();

        internal List<StripMark> Marks { get; } = new List<StripMark>();

        internal Rect Area { get; private set; }

        internal bool Wheeled { get; set; } = true;

        internal bool Held => GUIUtility.hotControl == control;

        internal bool Swiping => Held && swiped;

        internal void Begin(Rect area, int id)
        {
            Area = area;
            control = id;
            EventType type = Event.current.GetTypeForControl(id);
            if (type == EventType.MouseDown) pressed = Nowhere;
            clicking = type == EventType.MouseUp && Held && !swiped;
        }

        internal Rect Place(int slot, float scale)
        {
            var size = new Vector2(Strip.ColumnWidth, Strip.RowHeight) * scale;
            return new Rect(Area.x + Strip.AcrossOf(slot) - size.x * 0.5f, Area.y + Strip.DownOf(slot) - size.y * 0.5f, size.x, size.y);
        }

        internal bool Pressing(int slot) => Held && !swiped && pressed == slot;

        internal bool Clicked(int slot) => clicking && pressed == slot;

        internal void Press(int slot) => pressed = slot;

        internal void Steer(bool over, bool pointerHeld, float deltaTime)
        {
            Event input = Event.current;
            EventType type = input.GetTypeForControl(control);
            if (Held && (!GUI.enabled || type == EventType.Ignore || type == EventType.Repaint && !pointerHeld)) Release();
            if (type == EventType.MouseDown && input.button == 0 && over) Grab(input);
            else if (type == EventType.MouseDrag && Held) Follow(input);
            else if (type == EventType.MouseUp && Held)
            {
                Release();
                input.Use();
            }
            else if (type == EventType.ScrollWheel && over && Wheeled && Strip.Scrollable) Turn(input);
            else if (type == EventType.Repaint) Step(deltaTime);
        }

        private void Grab(Event input)
        {
            GUIUtility.hotControl = control;
            pressedAt = pointerAt = input.mousePosition.x;
            moved = 0f;
            swiped = false;
            input.Use();
        }

        private void Follow(Event input)
        {
            float x = input.mousePosition.x;
            swiped |= Mathf.Abs(x - pressedAt) > SwipeDistance;
            if (swiped) moved += x - pointerAt;
            pointerAt = x;
            input.Use();
        }

        private void Turn(Event input)
        {
            float turned = Mathf.Abs(input.delta.x) > Mathf.Abs(input.delta.y) ? input.delta.x : input.delta.y;
            if (turned != 0f) Strip.Advance(Math.Sign(turned));
            input.Use();
        }

        private void Step(float deltaTime)
        {
            if (Swiping) Strip.Drag(moved, deltaTime);
            moved = 0f;
            Strip.Step(Area.width, deltaTime);
        }

        private void Release()
        {
            GUIUtility.hotControl = 0;
            Strip.Release();
        }
    }
}
