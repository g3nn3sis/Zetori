// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;

namespace Zetori.Hud.Styles.Classic
{
    internal sealed class ClassicPill : Pill
    {
        private const float PillHeight = 44f;
        private const float TextSize = 20f;
        private const float TextHeight = 26f;
        private const string InitialDistance = "0.0m";

        private static readonly Vector2 PillSize = new Vector2(220f, PillHeight);

        private readonly PillKind kind;
        private readonly TextMeshProUGUI value;

        internal ClassicPill(PillKind kind, Transform parent, HudFlow flow) : base(HudBuild.Child(parent, "ClosestLava"))
        {
            this.kind = kind;
            GameObject root = Root.gameObject;
            Root.sizeDelta = PillSize;
            ClassicBox.Add(root);
            HudBuild.Row(root, new RectOffset(18, 18, 7, 7), 0f, TextAnchor.MiddleCenter, false);
            HudBuild.Fit(root, true, true);
            value = HudBuild.Text(Root, "Value", TextSize, BaseColor(kind), Alignment(kind, flow), FontStyles.Normal);
            HudBuild.Size(value.gameObject, -1f, TextHeight, -1f, TextHeight);
            if (kind == PillKind.ClosestLava) value.text = Format(kind, InitialDistance);
        }

        internal override float Height => PillHeight;

        protected override void Write(string text) => value.text = Format(kind, text);

        private static string Format(PillKind kind, string text) => kind switch
        {
            PillKind.ClosestLava => $"CLOSEST LAVA  <color=#FFFFFF>{text}</color>",
            PillKind.KillFeed => $"<color=#{HudColors.TaggedHex}>{text}</color>  TAGGED",
            _ => text
        };

        private static Color BaseColor(PillKind kind) => kind == PillKind.ClosestLava ? HudColors.Accent : Color.white;

        private static TextAlignmentOptions Alignment(PillKind kind, HudFlow flow) => kind switch
        {
            PillKind.ClosestLava => TextAlignmentOptions.Center,
            PillKind.KillFeed => flow.Mirrored ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft,
            _ => TextAlignmentOptions.Midline
        };
    }
}
