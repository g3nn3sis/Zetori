// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Player.Rig;
using TMPro;
using UnityEngine;

namespace Zetori.Hud.Styles.Glass
{
    internal sealed class GlassPill : Pill
    {
        private const float PillHeight = 42f;
        private const float Radius = 10f;
        private const float Spacing = 10f;
        private const float FaceSize = 22f;
        private const float LabelSize = 16f;
        private const float ValueSize = 20f;
        private const int Padding = 16;
        private const int FacePadding = 8;

        private readonly GlassPane pane;
        private readonly GlassFace? face;
        private readonly TextMeshProUGUI value;

        internal GlassPill(PillKind kind, Transform parent) : base(HudBuild.Child(parent, "Pill"))
        {
            GameObject root = Root.gameObject;
            bool faced = kind == PillKind.KillFeed;
            pane = GlassPane.AddBody(root, Radius);
            HudBuild.Row(root, new RectOffset(faced ? FacePadding : Padding, Padding, 0, 0), Spacing, TextAnchor.MiddleLeft, false);
            HudBuild.Fit(root, true, true);
            HudBuild.Size(root, -1f, PillHeight, -1f, PillHeight);
            if (faced) face = new GlassFace(Root, FaceSize);
            else AddLabel("Closest lava");
            value = HudBuild.Text(Root, "Value", ValueSize, GlassColors.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            if (faced) AddLabel("tagged");
            else value.text = "0.0m";
        }

        internal override float Height => PillHeight;

        internal override void Paint(RigSkin? skin) => face?.Show(skin, true);

        internal override void Tint(Color player) => pane.Tint = GlassColors.TintOf(player);

        protected override void Write(string text) => value.text = text;

        private void AddLabel(string text) =>
            HudBuild.Text(Root, "Label", LabelSize, GlassColors.Dim, TextAlignmentOptions.MidlineLeft, FontStyles.Normal).text = text;
    }
}
