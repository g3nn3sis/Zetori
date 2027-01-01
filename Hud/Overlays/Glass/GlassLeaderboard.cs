// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud.Styles.Glass;
using Zetori.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Overlays.Glass
{
    internal sealed class GlassLeaderboard : LeaderboardView
    {
        private const float PanelWidth = 340f;
        private const float RowHeight = 40f;
        private const float Radius = 12f;
        private const float RowRadius = 8f;
        private const float RowSpacing = 2f;
        private const float Spacing = 10f;
        private const float NumberWidth = 18f;
        private const float FaceSize = 24f;
        private const float IconSize = 20f;
        private const float FpsWidth = 64f;

        private sealed class Row
        {
            internal GameObject Go = null!;
            internal GameObject Plate = null!;
            internal TMP_Text Number = null!;
            internal GlassFace Face = null!;
            internal TMP_Text Name = null!;
            internal TMP_Text Fps = null!;
            internal Image Platform = null!;
            internal int FpsValue = int.MinValue;
        }

        private readonly List<Row> rows = new List<Row>();
        private readonly RectTransform root;
        private readonly RectTransform panel;
        private readonly GlassPane pane;
        private Color tint;

        internal GlassLeaderboard(RectTransform canvas)
        {
            root = HudBuild.Child(canvas, "Leaderboard");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.zero;
            root.pivot = Vector2.zero;
            HudBuild.Column(root.gameObject, new RectOffset(0, 0, 0, 0), 0f, TextAnchor.UpperLeft, true);
            HudBuild.Fit(root.gameObject, true, true);
            panel = HudBuild.Child(root, "Panel");
            pane = GlassPane.AddBody(panel.gameObject, Radius);
            HudBuild.Column(panel.gameObject, new RectOffset(6, 6, 6, 6), RowSpacing, TextAnchor.UpperLeft, true);
            HudBuild.Size(panel.gameObject, PanelWidth, -1f, -1f, -1f);
            panel.gameObject.SetActive(false);
        }

        internal override RectTransform Root => root;

        internal override int RowCount => rows.Count;

        internal override void Set(int index, in LeaderboardRow row)
        {
            Row target = RowAt(index);
            SetText(target.Number, row.Number);
            SetText(target.Name, row.Name);
            FontStyles style = row.Selected ? FontStyles.Bold : FontStyles.Normal;
            if (target.Name.fontStyle != style) target.Name.fontStyle = style;
            SetActive(target.Plate, row.Selected);
            target.Face.Show(row.Skin, row.Tagged);
            if (index == 0) tint = Color.clear;
            if (row.Selected) tint = GlassColors.TintOf(row.Color);
            ShowFps(target.Fps, ref target.FpsValue, row);
            if (row.ShowFps && row.Fps >= FrameRateThresholds.Good && target.Fps.color != GlassColors.Dim) target.Fps.color = GlassColors.Dim;
            ShowIcon(target.Platform, row.ShowIcon, row.Icon);
        }

        internal override void HideFrom(int index)
        {
            for (int i = index; i < rows.Count; i++) SetActive(rows[i].Go, false);
            SetActive(panel.gameObject, index > 0);
            pane.Tint = tint;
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
            RectTransform rect = HudBuild.Child(panel, $"Row{rows.Count}");
            GameObject go = rect.gameObject;
            HudBuild.Row(go, new RectOffset(10, 12, 0, 0), Spacing, TextAnchor.MiddleLeft, false);
            HudBuild.Size(go, -1f, RowHeight, -1f, RowHeight);
            GameObject plate = HudBuild.Overlay(rect, "Plate", 0f, 0f).gameObject;
            GlassPane.AddPlate(plate, RowRadius);
            plate.SetActive(false);

            TMP_Text number = HudBuild.Text(rect, "Number", 16f, GlassColors.Dim, TextAlignmentOptions.Midline, FontStyles.Normal);
            HudBuild.Size(number.gameObject, NumberWidth, -1f, NumberWidth, -1f);
            var face = new GlassFace(rect, FaceSize);
            TMP_Text name = HudBuild.Text(rect, "Name", 20f, GlassColors.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            HudBuild.Size(name.gameObject, -1f, -1f, -1f, -1f, 1f);
            TMP_Text fps = HudBuild.Text(rect, "Fps", 15f, GlassColors.Dim, TextAlignmentOptions.MidlineRight, FontStyles.Normal);
            HudBuild.Size(fps.gameObject, FpsWidth, -1f, FpsWidth, -1f);
            Image platform = Icon(rect, IconSize);
            return new Row { Go = go, Plate = plate, Number = number, Face = face, Name = name, Fps = fps, Platform = platform };
        }
    }
}
