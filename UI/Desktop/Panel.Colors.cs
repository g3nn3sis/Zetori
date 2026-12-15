// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop
{
    internal sealed partial class Panel
    {
        public void ColorSwatch(Color color) => DrawSwatch(NextRect(ButtonHeight), color);

        private void DrawSwatch(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            skin.DrawAccentPill(area);
            skin.DrawPill(new Rect(area.x + 1f, area.y + 1f, area.width - 2f, area.height - 2f), new Color(color.r, color.g, color.b, 1f));
        }

        public Color ColorPicker(Color color)
        {
            int index = pickerIndex++;
            Vector3 hsv = RememberedHsv(index, color);
            float size = Mathf.Min(ContentWidth - 2f, WheelSize);
            Rect row = NextRect(size);
            var wheel = new Rect(row.center.x - size * 0.5f, row.y, size, size);
            bool changed = PickOnWheel(wheel, ref hsv);
            float brightness = SlideTrack(NextRect(SliderHeight), hsv.z, 0f, 1f, sliderIndex++, Color.HSVToRGB(hsv.x, hsv.y, 1f), ValueBarThickness);
            if (!Mathf.Approximately(brightness, hsv.z))
            {
                hsv.z = brightness;
                changed = true;
            }
            Color picked = changed ? Color.HSVToRGB(hsv.x, hsv.y, hsv.z) : color;
            Rect swatch = NextRect(SwatchHeight);
            DrawSwatch(swatch, picked);
            lastControl = Rect.MinMaxRect(row.xMin, row.yMin, swatch.xMax, swatch.yMax);
            pickedColors[index] = (picked, hsv);
            return picked;
        }

        private Vector3 RememberedHsv(int index, Color color)
        {
            if (pickedColors.TryGetValue(index, out (Color Color, Vector3 Hsv) remembered) && SameColor(remembered.Color, color)) return remembered.Hsv;
            Color.RGBToHSV(color, out float hue, out float saturation, out float brightness);
            return new Vector3(hue, saturation, brightness);
        }

        private static bool SameColor(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) <= ColorTolerance && Mathf.Abs(a.g - b.g) <= ColorTolerance && Mathf.Abs(a.b - b.b) <= ColorTolerance;

        private bool PickOnWheel(Rect wheel, ref Vector3 hsv)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive, wheel);
            Event current = Event.current;
            Vector2 mouse = current.mousePosition;
            switch (current.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (!GUI.enabled || current.button != 0 || Vector2.Distance(mouse, wheel.center) > wheel.width * 0.5f + WheelGrabMargin || !InViewport(mouse)) return false;
                    GUIUtility.hotControl = id;
                    return PickAt(wheel, mouse, current, ref hsv);
                case EventType.MouseDrag:
                    return GUIUtility.hotControl == id && PickAt(wheel, mouse, current, ref hsv);
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != id) return false;
                    GUIUtility.hotControl = 0;
                    current.Use();
                    return false;
                case EventType.Repaint:
                    PaintWheel(wheel, hsv);
                    return false;
                default:
                    return false;
            }
        }

        private static bool PickAt(Rect wheel, Vector2 mouse, Event current, ref Vector3 hsv)
        {
            Vector2 picked = ColorWheel.HueSaturationAt(wheel, mouse);
            hsv.x = picked.x;
            hsv.y = picked.y;
            GUI.changed = true;
            current.Use();
            return true;
        }

        private void PaintWheel(Rect wheel, Vector3 hsv)
        {
            Color previous = DimWhenDisabled();
            GUI.DrawTexture(wheel, host.Wheel.Wheel);
            Vector2 marker = ColorWheel.PointOf(wheel, hsv.x, hsv.y);
            skin.DrawDisc(Centered(marker, MarkerSize + 2f), new Color(0f, 0f, 0f, 0.45f));
            skin.DrawDisc(Centered(marker, MarkerSize), Color.white);
            skin.DrawDisc(Centered(marker, MarkerCore), Color.HSVToRGB(hsv.x, hsv.y, 1f));
            GUI.color = previous;
        }
    }
}
