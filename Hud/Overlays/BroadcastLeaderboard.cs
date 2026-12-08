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
        private const int EdgePadding = 26;
        private const float NumberWidth = 30f;
        private const float SlashWidth = 44f;
        private const float SlashHeight = 30f;
        private const float IconSize = 22f;
        private const float FpsWidth = 64f;
        private const FontStyles Emphasis = FontStyles.Bold | FontStyles.Italic;

        private sealed class Row
        {
            internal GameObject Go = null!;
            internal TMP_Text Number = null!;
            internal Slant Slash = null!;
            internal TMP_Text Name = null!;
            internal TMP_Text Fps = null!;
            internal Image Platform = null!;
            internal int FpsValue = int.MinValue;
        }

        private readonly List<Row> rows = new List<Row>();
        private readonly RectTransform root;
        private readonly bool mirrored;

        internal BroadcastLeaderboard(RectTransform canvas, HudFlow flow)
        {
            mirrored = flow.Mirrored;
            root = HudBuild.Child(canvas, "Leaderboard");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.zero;
            root.pivot = Vector2.zero;
            HudBuild.Column(root.gameObject, new RectOffset(0, 0, 0, 0), RowSpacing, mirrored ? TextAnchor.UpperRight : TextAnchor.UpperLeft, true);
            HudBuild.Fit(root.gameObject, true, true);
        }

        internal override RectTransform Root => root;

        internal override int RowCount => rows.Count;

        internal override void Set(int index, in LeaderboardRow row)
        {
            Row target = RowAt(index);
            SetText(target.Number, row.Number);
            SetText(target.Name, row.Name);
            target.Slash.Texture = row.Skin.Texture;
            if (target.Slash.color != row.Skin.Tint) target.Slash.color = row.Skin.Tint;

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
            HudBuild.Row(go, new RectOffset(EdgePadding, EdgePadding, 0, 0), Spacing, mirrored ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, false);
            HudBuild.Size(go, -1f, RowHeight, -1f, RowHeight);
            AddBand(rect);

            var row = new Row { Go = go };
            TextAlignmentOptions inner = mirrored ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
            TextAlignmentOptions outer = mirrored ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;
            var build = new List<Action>
            {
                () => row.Number = Number(rect),
                () => row.Slash = AddSlash(rect),
                () => row.Name = Name(rect, inner),
                () => row.Fps = Fps(rect, outer),
                () => row.Platform = Icon(rect, IconSize)
            };
            if (mirrored) build.Reverse();
            foreach (Action step in build) step();
            return row;
        }

        private static void AddBand(RectTransform row) =>
            HudBuild.Overlay(row, "Band", 0f, 0f).gameObject.AddComponent<Slant>().color = HudColors.Band;

        private static TMP_Text Number(RectTransform row)
        {
            TMP_Text number = HudBuild.Text(row, "Number", 28f, Color.white, TextAlignmentOptions.Midline, Emphasis);
            HudBuild.Size(number.gameObject, NumberWidth, -1f, -1f, -1f);
            return number;
        }

        private static Slant AddSlash(RectTransform row)
        {
            RectTransform rect = HudBuild.Child(row, "Slash");
            Slant slash = rect.gameObject.AddComponent<Slant>();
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
            HudBuild.Size(fps.gameObject, FpsWidth, -1f, -1f, -1f);
            return fps;
        }
    }
}
