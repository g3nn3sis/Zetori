// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const float GlossTrack = 5, GlossKnob = 14, GlossKnobGrowth = 1.5f;
        private const float ComboInset = 9, RowBleed = 6, PlainInset = 5;
        private const float SideBySideShare = 0.46f, SideBySideGap = 8;
        private static readonly Color KnobShade = new(0, 0, 0, 0.35f);

        private (float Width, float Height) SwitchSize => Style.Gloss ? Style.Compact ? (26, 14) : (30, 16) : Style.Compact ? (20, 10) : (24, 12);

        private void RowSurface(Rect area)
        {
            if (!Style.Gloss)
            {
                Surface(area);
                return;
            }
            if (Event.current.type != EventType.Repaint) return;
            Color previous = Dim();
            float level = Highlight(area) / HoverAlpha;
            skin.DrawWash(new Rect(area.x - RowBleed, area.y, area.width + RowBleed * 2, area.height), WashAlpha * level);
            GUI.color = previous;
        }

        private bool BesideLabel(string label, float needed, out Rect caption, out Rect control)
        {
            caption = control = default;
            if (rows)
            {
                last = control = SettingRow(label, needed > 0 ? Mathf.Max(ChoiceRoom, needed + ButtonRoom) : ChoiceRoom, out caption);
                return true;
            }
            float width = Width - 2, room = width * SideBySideShare;
            if (!Style.Gloss || TextWidth(label, rowLabel!) > room || needed > width - room - SideBySideGap) return false;
            Rect area = Labelled(Line, label);
            caption = new Rect(area.x, area.y, room, area.height);
            last = control = Rect.MinMaxRect(area.x + room + SideBySideGap, area.y, area.xMax, area.yMax);
            Color previous = Dim(RestingRow);
            Write(caption, label, rowLabel!);
            GUI.color = previous;
            return true;
        }

        private void PaintGlossSlider(Rect row, float x, float share, bool held, Color? brightness)
        {
            Color previous = Dim();
            using (skin.Together())
            {
                Rect track = skin.Snapped(new Rect(row.x, row.center.y - GlossTrack / 2, row.width, GlossTrack));
                if (brightness is { } bright) skin.DrawBrightness(track, bright);
                else skin.DrawTrack(track, (x - row.x) / Mathf.Max(1, row.width), Accent(share));
                bool hover = GUI.enabled && Over(row);
                float growth = Ease(held ? 1 : hover ? 0.6f : 0, 1 / KnobGrowthSpeed) * GlossKnobGrowth;
                float side = Matched(Mathf.Min(GlossKnob + growth, row.height), track.height), core = Matched(side * 0.4f, side), pixel = UnitsPerPixel;
                Rect knob = skin.Snapped(new Rect(x - side / 2, track.y - (side - track.height) / 2, side, side));
                skin.DrawDisc(new Rect(knob.x - pixel, knob.y, side + pixel * 2, side + pixel * 2), KnobShade);
                skin.DrawDisc(knob, Color.white);
                skin.DrawDisc(new Rect(knob.x + (side - core) / 2, knob.y + (side - core) / 2, core, core), brightness is { } lit ? PanelSkin.WithAlpha(lit * share, 1) : Accent(share));
            }
            GUI.color = previous;
        }

        private void PaintGlossProgress(Rect row, float share)
        {
            Color previous = Dim();
            skin.DrawTrack(new Rect(row.x, row.center.y - GlossTrack / 2, row.width, GlossTrack), share, Accent(share));
            GUI.color = previous;
        }
    }
}
