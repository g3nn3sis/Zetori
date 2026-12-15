// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.Replay;
using Zetori.Replay.Timeline;
using Zetori.Shared.Dynamics;
using Zetori.UI.Gradients;
using UnityEngine;

namespace Zetori.UI.Toasts
{
    internal sealed class ToastFeed : IDisposable
    {
        internal const float MinimumWidth = 220f;
        internal const float MaximumWidth = 560f;
        internal const float Height = 30f;
        private const float Gap = 6f;
        private const float Margin = 12f;
        private const float SlideInSeconds = 0.18f;
        private const float LeaveSeconds = 0.2f;
        private const float SlideDistance = 48f;
        private const float LiftRate = 14f;
        internal const float DiscDiameter = 12f;
        internal const float DiscInset = 17f;
        internal const float TextInset = 35f;
        internal const float TextPadding = 8f;
        internal const float ProgressInset = 10f;
        internal const float ProgressThickness = 2f;
        internal const float ProgressBottom = 3f;
        internal const int FontSize = 11;

        private static readonly Color SuccessColor = new Color32(84, 204, 120, 255);
        private static readonly Color WarningColor = new Color32(255, 184, 48, 255);
        private static readonly Color RecordingColor = new Color32(232, 56, 56, 255);

        private readonly List<ToastEntry> entries = new List<ToastEntry>();
        private readonly PanelSkin skin = new PanelSkin();
        private GUIStyle? style;

        internal IReadOnlyList<ToastEntry> Entries => entries;

        internal static bool ScreenMatchesHeadset => CasterConfig.ToastScreenMatchesHeadset.Value && CameraManager.FilmsVrFirstPerson;

        internal static (float Alpha, float Offset) Motion(ToastEntry entry)
        {
            float appear = Easing.OutCubic(entry.Age / SlideInSeconds);
            float leave = entry.Leaving ? Easing.OutCubic(entry.LeaveAge / LeaveSeconds) : 0f;
            return (appear * (1f - leave), (1f - appear) * SlideDistance + leave * SlideDistance);
        }

        internal void Add(string message, ToastKind kind, float minimumSeconds = 0f)
        {
            float seconds = Mathf.Max(CasterConfig.ToastSeconds.Value, minimumSeconds);
            foreach (ToastEntry existing in entries)
            {
                if (existing.Message != message) continue;
                existing.Restart(seconds);
                return;
            }
            entries.Add(new ToastEntry(message, kind, seconds));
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
            if (entries.Count == 0 || ScreenMatchesHeadset) return;
            float size = CasterConfig.ToastScale.Value;
            skin.Ensure(UiScale.Factor * size, CasterConfig.PanelOpacity.Value, ColorSpace.Current.Color);
            Matrix4x4 previousMatrix = UiScale.Begin();
            GUI.matrix *= Matrix4x4.Scale(new Vector3(size, size, 1f));
            Color previousColor = GUI.color;
            try
            {
                foreach (ToastEntry entry in entries.ToArray()) DrawEntry(entry, size, previousColor);
            }
            finally
            {
                GUI.color = previousColor;
                GUI.matrix = previousMatrix;
            }
        }

        private void DrawEntry(ToastEntry entry, float size, Color baseColor)
        {
            (float alpha, float offset) = Motion(entry);
            Rect area = Place(entry, size, offset);
            Event current = Event.current;
            bool pointed = !entry.Leaving && area.Contains(current.mousePosition);
            entry.Hovered = pointed && !VrCameraRig.HeadsetActive;
            if (current.type == EventType.Repaint) PanelOrchestrator.Cover(new Rect(area.x * size, area.y * size, area.width * size, area.height * size));
            if (current.type == EventType.MouseDown && current.button == 0 && pointed)
            {
                entry.Leaving = true;
                current.Use();
            }
            GUI.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * alpha);
            skin.DrawShadow(area, alpha);
            skin.DrawFrame(area);
            skin.DrawDisc(new Rect(area.x + DiscInset - DiscDiameter * 0.5f, area.center.y - DiscDiameter * 0.5f, DiscDiameter, DiscDiameter), KindColor(entry.Kind));
            GUI.Label(new Rect(area.x + TextInset, area.y, area.width - TextInset - TextPadding, area.height), entry.Content, Style());
            float progress = Mathf.Clamp01(entry.Remaining / entry.Duration);
            skin.DrawAccentLine(new Rect(area.x + ProgressInset, area.yMax - ProgressBottom, (area.width - ProgressInset * 2f) * progress, ProgressThickness));
        }

        private void PushOutOverflow()
        {
            int visible = 0;
            foreach (ToastEntry entry in entries)
                if (!entry.Leaving) visible++;
            int limit = CasterConfig.ToastLimit.Value;
            for (int i = 0; i < entries.Count && visible > limit; i++)
            {
                if (entries[i].Leaving) continue;
                entries[i].Leaving = true;
                visible--;
            }
        }

        private Rect Place(ToastEntry entry, float size, float offset)
        {
            ToastCorner corner = CasterConfig.ToastPosition.Value;
            bool right = corner == ToastCorner.BottomRight || corner == ToastCorner.TopRight;
            bool top = corner == ToastCorner.TopRight || corner == ToastCorner.TopLeft;
            float width = Mathf.Clamp(TextInset + Style().CalcSize(entry.Content).x + TextPadding, MinimumWidth, MaximumWidth);
            float x = right ? UiScale.Width / size - Margin - width + offset : Margin - offset;
            float y = top
                ? Margin + TimelineInset(true) / size + entry.Lift
                : (UiScale.Height - TimelineInset(false)) / size - Margin - Height - entry.Lift;
            return new Rect(x, y, width, Height);
        }

        private static float TimelineInset(bool top) =>
            ReplaySession.IsReplaying && ReplayTimeline.DockedTop == top && CoreUI.TimelineVisible ? ReplayTimeline.Height : 0f;

        internal static Color KindColor(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Success: return SuccessColor;
                case ToastKind.Warning: return WarningColor;
                case ToastKind.Recording: return RecordingColor;
                default: return PanelGradient.Active ? PanelGradient.Sample(0.5f) : (Color)ColorSpace.Current.Color;
            }
        }

        private GUIStyle Style() => style ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = FontSize,
            wordWrap = false,
            richText = false,
            clipping = TextClipping.Clip,
            normal = { textColor = Color.white },
        };

        public void Dispose() => skin.Dispose();
    }
}
