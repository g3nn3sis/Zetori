// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud.Styles;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Overlays
{
    internal sealed class ClassicLeaderboard : LeaderboardView
    {
        private const float RowHeight = 42f;
        private const float IconSize = 26f;

        private static readonly Vector2 Origin = new Vector2(24f, 24f);
        private static readonly Vector2 RootSize = new Vector2(460f, 100f);

        private sealed class Row
        {
            internal GameObject Go = null!;
            internal TMP_Text Number = null!;
            internal TMP_Text Name = null!;
            internal TMP_Text Fps = null!;
            internal Image Platform = null!;
            internal int FpsValue = int.MinValue;
        }

        private readonly List<Row> rows = new List<Row>();
        private readonly RectTransform root;

        internal ClassicLeaderboard(RectTransform canvas)
        {
            root = HudBuild.Child(canvas, "Leaderboard");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.zero;
            root.pivot = Vector2.zero;
            root.anchoredPosition = Origin;
            root.sizeDelta = RootSize;
            HudBuild.Column(root.gameObject, new RectOffset(0, 0, 0, 0), 6f, TextAnchor.UpperLeft, true);
            HudBuild.Fit(root.gameObject, false, true);
        }

        internal override RectTransform Root => root;

        internal override int RowCount => rows.Count;

        internal override void Set(int index, in LeaderboardRow row)
        {
            Row target = RowAt(index);
            SetText(target.Number, row.Number);
            SetText(target.Name, row.Name);
            Color color = row.Tagged ? HudColors.Tagged : Color.white;
            if (target.Name.color != color) target.Name.color = color;
            FontStyles style = row.Selected ? FontStyles.Bold : FontStyles.Normal;
            if (target.Name.fontStyle != style) target.Name.fontStyle = style;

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
            ClassicBox.Add(go);
            HudBuild.Row(go, new RectOffset(16, 14, 6, 6), 10f, TextAnchor.MiddleLeft, false);
            HudBuild.Size(go, -1f, RowHeight, -1f, RowHeight);

            TMP_Text number = HudBuild.Text(rect, "Number", 20f, HudColors.Accent, TextAlignmentOptions.Center, FontStyles.Normal);
            HudBuild.Size(number.gameObject, 28f, 26f, 28f, 26f);
            TMP_Text name = HudBuild.Text(rect, "Name", 22f, Color.white, TextAlignmentOptions.Left, FontStyles.Normal);
            HudBuild.Size(name.gameObject, 0f, 28f, 0f, 28f, 1f);
            TMP_Text fps = HudBuild.Text(rect, "Fps", 15f, HudColors.FpsGood, TextAlignmentOptions.Right, FontStyles.Normal);
            HudBuild.Size(fps.gameObject, 68f, 24f, 68f, 24f);
            Image platform = Icon(rect, IconSize);

            return new Row { Go = go, Number = number, Name = name, Fps = fps, Platform = platform };
        }
    }
}
