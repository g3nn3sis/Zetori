// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Controls
{
    internal static class Widgets
    {
        public static int Tabs(int selected, string[] labels) => GUILayout.Toolbar(selected, labels);

        public static Vector2 Range(Vector2 value, float minimum, float maximum)
        {
            if (minimum > maximum) throw new ArgumentOutOfRangeException(nameof(minimum));
            value.y = Mathf.Clamp(value.y, minimum, maximum);
            value.x = Mathf.Clamp(GUILayout.HorizontalSlider(value.x, minimum, maximum), minimum, value.y);
            value.y = Mathf.Clamp(GUILayout.HorizontalSlider(value.y, minimum, maximum), value.x, maximum);
            return value;
        }

        public static bool? Confirm(string question, string accept = "Confirm", string cancel = "Cancel")
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label(question);
            GUILayout.BeginHorizontal();
            bool approved = GUILayout.Button(accept);
            bool declined = GUILayout.Button(cancel);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            if (approved) return true;
            if (declined) return false;
            return null;
        }

        public static void Image(Rect area, Texture texture)
        {
            if (Event.current.type == EventType.Repaint && texture)
                GUI.DrawTexture(area, texture, ScaleMode.ScaleToFit, true);
        }

        public static void Chart(Rect area, IReadOnlyList<float> samples, float minimum, float maximum, Color color)
        {
            if (Event.current.type != EventType.Repaint || samples.Count < 2 || maximum <= minimum) return;
            GUI.Box(area, GUIContent.none);
            GUI.BeginGroup(area);
            Matrix4x4 matrix = GUI.matrix;
            Color previous = GUI.color;
            try
            {
                GUI.color = color;
                float step = area.width / (samples.Count - 1);
                Vector2 start = Vector2.zero;
                for (int i = 0; i < samples.Count; i++)
                {
                    float height = Mathf.InverseLerp(minimum, maximum, samples[i]);
                    Vector2 end = new Vector2(i * step, area.height - 1f - height * (area.height - 2f));
                    if (i > 0)
                    {
                        Vector2 delta = end - start;
                        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, start);
                        GUI.DrawTexture(new Rect(start.x, start.y - 1f, delta.magnitude + 1f, 2f), Texture2D.whiteTexture);
                        GUI.matrix = matrix;
                    }
                    start = end;
                }
            }
            finally
            {
                GUI.color = previous;
                GUI.matrix = matrix;
                GUI.EndGroup();
            }
        }
    }
}
