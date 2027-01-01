// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class WindowSurface
    {
        private const float FoundSeconds = 1.8f, FoundWash = 0.2f, FoundMargin = 90;
        private Color? beforeFade;
        private bool flowing;
        private int pass;

        internal Rect Glide(Rect area, string group, string name)
        {
            if (Shell == null) return area;
            RowSpot spot = SpotOf(group, name);
            if (Event.current.type == EventType.Repaint)
            {
                bool still = ReduceMotion || flowing || current.PaintedWidth != Width;
                spot.Step(area.y, ControlDelta, Time.frameCount, still, current.PaintedAt == Time.frameCount - 1);
            }
            area.y += spot.Shift;
            if (spot.Level < 1)
            {
                beforeFade = GUI.color;
                GUI.color *= new Color(1, 1, 1, spot.Level);
            }
            if (name.Length > 0) Seek(area, name);
            return last = area;
        }

        private RowSpot SpotOf(string group, string name)
        {
            for (int repeat = 0; ; repeat++)
            {
                if (!current.Spots.TryGetValue((group, name, repeat), out RowSpot spot)) current.Spots.Add((group, name, repeat), spot = new RowSpot());
                if (spot.Claim(pass)) return spot;
            }
        }

        private void Seek(Rect area, string name)
        {
            if (Shell == null || Event.current.type != EventType.Repaint) return;
            if (current.SoughtRow == name) Found(area);
            PaintFound(area, name);
        }

        private Rect Labelled(float height, string name) => Glide(Reserve(height), string.Empty, name);

        internal void EndFade()
        {
            if (beforeFade is not { } color) return;
            GUI.color = color;
            beforeFade = null;
        }

        internal void Bring(Rect area)
        {
            if (!QuadBatch.Sees(area)) foundAt = GUIUtility.GUIToScreenPoint(area.position).y - FoundMargin;
        }

        private void Found(Rect area)
        {
            (current.FoundRow, current.FoundAge, current.SoughtRow) = (current.SoughtRow, 0, null);
            foundAt = GUIUtility.GUIToScreenPoint(area.position).y - FoundMargin;
        }

        private void PaintFound(Rect area, string label)
        {
            if (current.FoundRow != label) return;
            current.FoundAge += Time.unscaledDeltaTime / FoundSeconds;
            if (current.FoundAge >= 1) current.FoundRow = null;
            else skin.DrawWash(new Rect(area.x - RowBleed, area.y, area.width + RowBleed * 2, area.height), FoundWash * (1 - current.FoundAge));
        }
    }
}
