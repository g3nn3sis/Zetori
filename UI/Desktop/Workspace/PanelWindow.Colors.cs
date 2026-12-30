// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private Texture2D Disc()
        {
            if (wheel != null) return wheel;
            const int size = 192;
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = (i % size + .5f) / 96 - 1, y = (i / size + .5f) / 96 - 1;
                float s = Mathf.Sqrt(x * x + y * y);
                var c = Color.HSVToRGB(Mathf.Repeat(Mathf.Atan2(y, x) / (2 * Mathf.PI), 1), Mathf.Min(s, 1), 1);
                c.a = Mathf.Clamp01((1 - s) * 96);
                pixels[i] = c;
            }
            wheel = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            wheel.SetPixels32(pixels);
            wheel.Apply(false, true);
            return wheel;
        }

        public void ColorSwatch(Color color) => Swatch(Reserve(Line), color);

        private void Swatch(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = Dim();
            try
            {
                if (Style.Gloss)
                {
                    skin.DrawSwatch(area, color);
                    return;
                }
                skin.DrawAccentPill(area);
                skin.DrawPill(Shrunk(area, 1), PanelSkin.WithAlpha(color, 1));
            }
            finally { GUI.color = previous; }
        }

        public Color ColorPicker(Color color)
        {
            int key = sequence++;
            Color.RGBToHSV(color, out float hue, out float saturation, out float brightness);
            if (current.Hues.TryGetValue(key, out var old) && old.Value == color)
            {
                hue = old.Hue;
                if (brightness == 0) saturation = old.Saturation;
            }
            var area = Narrow(Reserve(Mathf.Clamp(Width - 2, 1, 120)), PickerRoom);
            float size = Mathf.Max(1, Mathf.Min(area.width, area.height));
            var disc = new Rect(area.center.x - size / 2, area.center.y - size / 2, size, size);
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive, disc);
            Vector2 relative = (e.mousePosition - disc.center) * 2 / size;
            if (pointerInside && GUI.enabled && e.GetTypeForControl(id) == EventType.MouseDown && e.button == 0 && relative.sqrMagnitude <= 1)
                GUIUtility.hotControl = id;
            bool adjustSaturation = current.SaturationFocus.Contains(key);
            if (Navigation.Take(disc, host.Typing, out int step, ControlRole.Other))
            {
                if (adjustSaturation) current.SaturationFocus.Remove(key);
                else current.SaturationFocus.Add(key);
            }
            bool changed = step != 0;
            if (changed)
            {
                if (adjustSaturation) saturation = Mathf.Clamp01(saturation + step * PanelNavigation.StepFraction);
                else hue = Mathf.Repeat(hue + step * PanelNavigation.StepFraction, 1);
            }
            if (GUIUtility.hotControl == id)
            {
                if (!GUI.enabled || e.rawType == EventType.MouseUp || e.type == EventType.Ignore)
                {
                    GUIUtility.hotControl = 0;
                    if (e.type == EventType.MouseUp) e.Use();
                }
                else if (e.type == EventType.MouseDown || e.type == EventType.MouseDrag)
                {
                    hue = Mathf.Repeat(Mathf.Atan2(-relative.y, relative.x) / (2 * Mathf.PI), 1);
                    saturation = Mathf.Clamp01(relative.magnitude);
                    changed = true;
                    e.Use();
                }
            }
            Color bright = Color.HSVToRGB(hue, saturation, 1);
            if (e.type == EventType.Repaint)
            {
                float angle = hue * 2 * Mathf.PI;
                var point = disc.center + new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle)) * saturation * size * 0.5f;
                Color previous = Dim();
                try
                {
                    Settle();
                    GUI.DrawTexture(disc, Disc());
                    skin.DrawDisc(new Rect(point.x - 6.5f, point.y - 6.5f, 13, 13), new Color(0, 0, 0, 0.45f));
                    skin.DrawDisc(new Rect(point.x - 5.5f, point.y - 5.5f, 11, 11), Color.white);
                    skin.DrawDisc(new Rect(point.x - 3.5f, point.y - 3.5f, 7, 7), bright);
                }
                finally { GUI.color = previous; }
            }
            Rect lightness = Narrow(Reserve(TrackHeight), PickerRoom);
            float light = Slide(lightness, brightness, 0, 1, bright);
            Navigation.Take(lightness, host.Typing, out int lightStep, ControlRole.Other);
            if (lightStep != 0) light = Mathf.Clamp01(light + lightStep * PanelNavigation.StepFraction);
            if (GUI.enabled && (changed || light != brightness))
            {
                float alpha = color.a;
                color = Color.HSVToRGB(hue, saturation, light);
                color.a = alpha;
            }
            current.Hues[key] = (color, hue, saturation);
            Rect swatch = Narrow(Reserve(TrackHeight), PickerRoom);
            Swatch(swatch, color);
            last = Rect.MinMaxRect(area.xMin, area.yMin, swatch.xMax, swatch.yMax);
            return color;
        }
    }
}
