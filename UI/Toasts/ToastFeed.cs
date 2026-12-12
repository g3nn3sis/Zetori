// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.GameCamera.Vr;
using Zetori.Replay;
using Zetori.Replay.Timeline;
using Zetori.Shared.Dynamics;
using UnityEngine;

namespace Zetori.UI.Toasts
{
    internal sealed class ToastFeed : IDisposable
    {
        private const int MaximumVisible = 4;
        private const float Width = 220f;
        private const float Height = 30f;
        private const float Gap = 6f;
        private const float Margin = 12f;
        private const float Duration = 2.6f;
        private const float SlideInSeconds = 0.18f;
        private const float LeaveSeconds = 0.2f;
        private const float SlideDistance = 48f;
        private const float LiftRate = 14f;
        private const float DiscDiameter = 12f;
        private const float DiscInset = 11f;
        private const float TextInset = 31f;
        private const float TextPadding = 8f;
        private const float ProgressInset = 10f;
        private const float ProgressThickness = 2f;
        private const float ProgressBottom = 3f;
        private const int FontSize = 11;

        private static readonly Color SuccessColor = new Color32(84, 204, 120, 255);
        private static readonly Color WarningColor = new Color32(255, 184, 48, 255);
        private static readonly Color RecordingColor = new Color32(232, 56, 56, 255);

        private readonly List<ToastEntry> entries = new List<ToastEntry>();
        private readonly PanelSkin skin = new PanelSkin();
        private GUIStyle? style;

        internal void Add(string message, ToastKind kind)
        {
            foreach (ToastEntry existing in entries)
            {
                if (existing.Message != message) continue;
                existing.Restart();
                return;
            }
            entries.Add(new ToastEntry(message, kind, Duration));
            PushOutOverflow();
        }

        internal void Tick(float deltaTime)
        {
            if (entries.Count == 0) return;
            int slot = 0;
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                ToastEntry entry = entries[i];
                entry.Age += deltaTime;
                if (entry.Leaving) entry.LeaveAge += deltaTime;
                else
                {
                    if (!entry.Hovered) entry.Remaining -= deltaTime;
                    if (entry.Remaining <= 0f) entry.Leaving = true;
                }
                if (entry.Leaving) continue;
                entry.Lift = Easing.Approach(entry.Lift, slot * (Height + Gap), LiftRate, deltaTime);
                slot++;
            }
            entries.RemoveAll(entry => entry.Leaving && entry.LeaveAge >= LeaveSeconds);
        }

        internal void Draw()
        {
            if (entries.Count == 0 || VrCameraRig.HeadsetActive) return;
            skin.Ensure(UiScale.Factor, CasterConfig.PanelOpacity.Value, ColorSpace.Current.Color);
            Matrix4x4 previousMatrix = UiScale.Begin();
            Color previousColor = GUI.color;
            try
            {
                foreach (ToastEntry entry in entries.ToArray()) DrawEntry(entry, previousColor);
            }
            finally
            {
                GUI.color = previousColor;
                GUI.matrix = previousMatrix;
            }
        }

        private void DrawEntry(ToastEntry entry, Color baseColor)
        {
            float appear = Easing.OutCubic(entry.Age / SlideInSeconds);
            float leave = entry.Leaving ? Easing.OutCubic(entry.LeaveAge / LeaveSeconds) : 0f;
            float alpha = appear * (1f - leave);
            float offset = (1f - appear) * SlideDistance + leave * SlideDistance;
            Rect area = new Rect(UiScale.Width - Margin - Width + offset, Bottom() - Height - entry.Lift, Width, Height);
            Event current = Event.current;
            entry.Hovered = !entry.Leaving && area.Contains(current.mousePosition);
            if (current.type == EventType.Repaint) PanelOrchestrator.Cover(area);
            if (current.type == EventType.MouseDown && current.button == 0 && entry.Hovered)
            {
                entry.Leaving = true;
                current.Use();
            }
            GUI.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * alpha);
            skin.DrawShadow(area, alpha);
            skin.DrawFrame(area);
            skin.DrawDisc(new Rect(area.x + DiscInset - DiscDiameter * 0.5f, area.center.y - DiscDiameter * 0.5f, DiscDiameter, DiscDiameter), KindColor(entry.Kind));
            GUI.Label(new Rect(area.x + TextInset, area.y, area.width - TextInset - TextPadding, area.height), entry.Message, Style());
            float progress = Mathf.Clamp01(entry.Remaining / entry.Duration);
            skin.DrawAccentLine(new Rect(area.x + ProgressInset, area.yMax - ProgressBottom, (area.width - ProgressInset * 2f) * progress, ProgressThickness));
        }

        private void PushOutOverflow()
        {
            int visible = 0;
            foreach (ToastEntry entry in entries)
                if (!entry.Leaving) visible++;
            for (int i = 0; i < entries.Count && visible > MaximumVisible; i++)
            {
                if (entries[i].Leaving) continue;
                entries[i].Leaving = true;
                visible--;
            }
        }

        private static float Bottom()
        {
            float bottom = UiScale.Height - Margin;
            if (ReplaySession.IsReplaying && !ReplayTimeline.DockedTop && CoreUI.TimelineVisible) bottom -= ReplayTimeline.Height;
            return bottom;
        }

        private Color KindColor(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Success: return SuccessColor;
                case ToastKind.Warning: return WarningColor;
                case ToastKind.Recording: return RecordingColor;
                default: return ColorSpace.Current.Color;
            }
        }

        private GUIStyle Style() => style ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = FontSize,
            wordWrap = false,
            clipping = TextClipping.Clip,
            normal = { textColor = Color.white },
        };

        public void Dispose() => skin.Dispose();
    }
}
