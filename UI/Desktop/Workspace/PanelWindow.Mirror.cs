// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const float StageFloor = 0.86f;
        private const float StageRest = 0.75f;
        private const float StageLightSeconds = 0.18f;
        private const float StageCaptionInset = 6;
        private const string NoPicture = "Preview unavailable";
        private Vector2 mirrorMoved;
        private float stageLight = StageRest;

        internal MirrorTouch Mirror(Texture? image, float height, string notice, string missing = NoPicture)
        {
            Rect area = Reserve(height);
            MirrorTouch touch = Turned(area, image != null);
            if (Event.current.type != EventType.Repaint) return touch;
            bool lit = image != null && (touch.Held || GUI.enabled && Over(area));
            stageLight = Approach(stageLight, lit ? 1 : StageRest, StageLightSeconds, 1 - StageRest);
            Color previous = Dim();
            using (skin.Together())
            {
                skin.DrawControlGlow(area, (stageLight - StageRest) / (1 - StageRest));
                skin.DrawControl(area, true, 0);
                skin.DrawStage(Shrunk(area, 1), StageFloor, stageLight);
            }
            if (image != null)
            {
                Settle();
                float corner = Mathf.Max(0, Style.ControlRadius - 1);
                GUI.DrawTexture(Shrunk(area, 1), image, ScaleMode.ScaleAndCrop, true, 0, GUI.color, Vector4.zero, Vector4.one * corner);
            }
            GUI.color = previous;
            if (image == null) Caption(area, missing, centred!, 0.7f);
            if (notice.Length > 0) PaintNotice(area, notice);
            return touch;
        }

        internal void Stage(Rect area, Texture? image)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = Dim();
            using (skin.Together())
            {
                skin.DrawControl(area, true, 0);
                skin.DrawStage(Shrunk(area, 1), StageFloor, StageRest);
            }
            if (image != null)
            {
                Settle();
                GUI.DrawTexture(Shrunk(area, 1), image, ScaleMode.ScaleAndCrop, true, 0, GUI.color, Vector4.zero, Vector4.one * Mathf.Max(0, Style.ControlRadius - 1));
            }
            GUI.color = previous;
        }

        private void PaintNotice(Rect stage, string notice)
        {
            var area = new Rect(stage.x + StageCaptionInset, stage.yMax - Line - StageCaptionInset, stage.width - StageCaptionInset * 2, Line);
            skin.DrawControl(area, true, HoverAlpha);
            Caption(Shrunk(area, 2), notice, centred!);
        }

        private MirrorTouch Turned(Rect area, bool available)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive, area);
            Event input = Event.current;
            EventType type = input.GetTypeForControl(control);
            bool held = GUIUtility.hotControl == control;
            if (held && (!available || !GUI.enabled || type == EventType.Ignore || type == EventType.Repaint && !Pointer.Held))
            {
                GUIUtility.hotControl = 0;
                return default;
            }
            switch (type)
            {
                case EventType.MouseDown when available && GUI.enabled && input.button == 0 && Over(area):
                    GUIUtility.hotControl = control;
                    mirrorMoved = Vector2.zero;
                    bool faced = input.clickCount == 2;
                    input.Use();
                    return new MirrorTouch(false, faced, Vector2.zero);
                case EventType.MouseDrag when held:
                    mirrorMoved += new Vector2(input.delta.x / area.width, -input.delta.y / area.height);
                    input.Use();
                    return default;
                case EventType.MouseUp when held:
                    GUIUtility.hotControl = 0;
                    input.Use();
                    return default;
                case EventType.Repaint when held:
                    Vector2 moved = mirrorMoved;
                    mirrorMoved = Vector2.zero;
                    return new MirrorTouch(true, false, moved);
                default:
                    return default;
            }
        }
    }
}
