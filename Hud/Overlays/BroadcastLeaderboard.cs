// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud.Styles;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Overlays
{
    internal sealed class BroadcastLeaderboard : LeaderboardView
    {
        private const float RowHeight = 40f;
        private const float RowSpacing = 4f;
        private const float Spacing = 8f;
        private const float FadeLength = 120f;
        private const float StripWidth = 3f;
        private const float NumberWidth = 30f;
        private const float SlashWidth = 10f;
        private const float SlashHeight = 28f;
        private const float IconSize = 22f;
        private const float FpsWidth = 64f;
        private const float BandAlpha = 0.8f;
        private const float SelectedBandAlpha = 0.95f;
        private const FontStyles Emphasis = FontStyles.Bold | FontStyles.Italic;

        private sealed class Row
        {
            internal GameObject Go = null!;
            internal FadeBand Band = null!;
            internal Image Strip = null!;
            internal TMP_Text Number = null!;
            internal Slash Slash = null!;
            internal TMP_Text Name = null!;
            internal Image Platform = null!;
            internal TMP_Text Fps = null!;
            internal int FpsValue = int.MinValue;
        }

        private readonly List<Row> rows = new List<Row>();
        private readonly RectTransform root;
        private readonly HudFlow flow;

        internal BroadcastLeaderboard(RectTransform canvas, HudFlow flow)
        {
            this.flow = flow;
            root = HudBuild.Child(canvas, "Leaderboard");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.zero;
            root.pivot = Vector2.zero;
            HudBuild.Column(root.gameObject, new RectOffset(0, 0, 0, 0), RowSpacing, flow.Mirrored ? TextAnchor.UpperRight : TextAnchor.UpperLeft, true);
            HudBuild.Fit(root.gameObject, true, true);
        }

        internal override RectTransform Root => root;

        internal override int RowCount => rows.Count;

        internal override void Set(int index, in LeaderboardRow row)
        {
            Row target = RowAt(index);
            SetText(target.Number, row.Number);
            SetText(target.Name, row.Name);
            Color slash = row.Tagged ? HudColors.Tagged : HudColors.UntaggedSlash;
            if (target.Slash.color != slash) target.Slash.color = slash;
            Color band = HudColors.Band;
            band.a = row.Selected ? SelectedBandAlpha : BandAlpha;
            if (target.Band.color != band) target.Band.color = band;
            if (target.Strip.enabled != row.Selected) target.Strip.enabled = row.Selected;

            SetActive(target.Fps.gameObject, row.ShowFps);
            if (row.ShowFps && row.Fps != target.FpsValue)
            {
                target.FpsValue = row.Fps;
                target.Fps.text = $"{row.Fps} FPS";
                target.Fps.color = HudColors.Fps(row.Fps);
            }

            ShowIcon(target.Platform, row.ShowIcon, row.Icon);
        }

        internal override void HideFrom(int index)
        {
            for (int i = index; i < rows.Count; i++) SetActive(rows[i].Go, false);
        }

        private Row RowAt(int index)
        {
            while (rows.Count <= index) rows.Add(CreateRow());
            Row row = rows[index];
            SetActive(row.Go, true);
            return row;
        }

        private Row CreateRow()
        {
            RectTransform rect = HudBuild.Child(root, $"Row{rows.Count}");
            GameObject go = rect.gameObject;
            bool mirrored = flow.Mirrored;
            RectOffset padding = mirrored ? new RectOffset(12, 16, 0, 0) : new RectOffset(16, 12, 0, 0);
            HudBuild.Row(go, padding, Spacing, mirrored ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, false);
            HudBuild.Size(go, -1f, RowHeight, -1f, RowHeight);

            var row = new Row { Go = go, Band = AddBand(rect), Strip = AddStrip(rect, mirrored) };
            TextAlignmentOptions inner = mirrored ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
            TextAlignmentOptions outer = mirrored ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;
            var build = new List<Action>
            {
                () => row.Number = Number(rect),
                () => row.Slash = AddSlash(rect),
                () => row.Name = Name(rect, inner),
                () => row.Platform = Icon(rect, IconSize),
                () => row.Fps = Fps(rect, outer)
            };
            if (mirrored) build.Reverse();
            foreach (Action step in build) step();
            return row;
        }

        private FadeBand AddBand(RectTransform row)
        {
            float left = flow.Fade == BandFade.TowardRight ? 0f : FadeLength;
            float right = flow.Fade == BandFade.TowardLeft ? 0f : FadeLength;
            FadeBand band = HudBuild.Overlay(row, "Band", left, right).gameObject.AddComponent<FadeBand>();
            band.Fade = flow.Fade;
            band.FadeLength = FadeLength;
            band.color = HudColors.Band;
            return band;
        }

        private static Image AddStrip(RectTransform row, bool mirrored)
        {
            RectTransform rect = HudBuild.Overlay(row, "Strip", 0f, 0f);
            float edge = mirrored ? 1f : 0f;
            rect.anchorMin = new Vector2(edge, 0f);
            rect.anchorMax = new Vector2(edge, 1f);
            rect.pivot = new Vector2(edge, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.sizeDelta = new Vector2(StripWidth, 0f);
            Image strip = rect.gameObject.AddComponent<Image>();
            strip.color = HudColors.Accent;
            strip.raycastTarget = false;
            strip.enabled = false;
            return strip;
        }

        private static TMP_Text Number(RectTransform row)
        {
            TMP_Text number = HudBuild.Text(row, "Number", 28f, Color.white, TextAlignmentOptions.Midline, Emphasis);
            HudBuild.Size(number.gameObject, NumberWidth, -1f, NumberWidth, -1f);
            return number;
        }

        private static Slash AddSlash(RectTransform row)
        {
            RectTransform rect = HudBuild.Child(row, "Slash");
            Slash slash = rect.gameObject.AddComponent<Slash>();
            slash.color = HudColors.UntaggedSlash;
            HudBuild.Size(rect.gameObject, SlashWidth, SlashHeight, SlashWidth, SlashHeight);
            return slash;
        }

        private static TMP_Text Name(RectTransform row, TextAlignmentOptions alignment)
        {
            TMP_Text name = HudBuild.Text(row, "Name", 24f, Color.white, alignment, Emphasis);
            HudBuild.Size(name.gameObject, -1f, -1f, -1f, -1f, 1f);
            return name;
        }

        private static TMP_Text Fps(RectTransform row, TextAlignmentOptions alignment)
        {
            TMP_Text fps = HudBuild.Text(row, "Fps", 16f, HudColors.FpsGood, alignment, FontStyles.Italic);
            HudBuild.Size(fps.gameObject, FpsWidth, -1f, FpsWidth, -1f);
            return fps;
        }
    }
}
