// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;

namespace Zetori.Hud.Styles
{
    internal sealed class BroadcastPill : Pill
    {
        private const float PillHeight = 36f;
        private const float FadeLength = 48f;
        private const float Spacing = 8f;
        private const float SlashWidth = 10f;
        private const float SlashHeight = 24f;
        private const float LabelSize = 14f;
        private const float ValueSize = 22f;
        private const float AlertSize = 20f;
        private const FontStyles Emphasis = FontStyles.Bold | FontStyles.Italic;

        private readonly TextMeshProUGUI value;

        internal BroadcastPill(PillKind kind, Transform parent, HudFlow flow) : base(HudBuild.Child(parent, "Pill"))
        {
            GameObject root = Root.gameObject;
            HudBuild.Row(root, new RectOffset(14, 14, 4, 4), Spacing, Alignment(flow), false);
            HudBuild.Fit(root, true, true);
            HudBuild.Size(root, -1f, PillHeight, -1f, PillHeight);
            AddBand(flow);
            if (!flow.Mirrored) AddSlash(kind);
            if (kind == PillKind.ClosestLava) AddLabel("CLOSEST LAVA");
            value = HudBuild.Text(Root, "Value", kind == PillKind.CheatAlert ? AlertSize : ValueSize, Color.white, TextAlignmentOptions.MidlineLeft, Emphasis);
            if (kind == PillKind.ClosestLava) value.text = "0.0m";
            if (kind == PillKind.KillFeed) AddLabel("TAGGED");
            if (flow.Mirrored) AddSlash(kind);
        }

        internal override float Height => PillHeight;

        protected override void Write(string text) => value.text = text;

        private void AddBand(HudFlow flow)
        {
            float left = flow.Fade == BandFade.TowardRight ? 0f : FadeLength;
            float right = flow.Fade == BandFade.TowardLeft ? 0f : FadeLength;
            FadeBand band = HudBuild.Overlay(Root, "Band", left, right).gameObject.AddComponent<FadeBand>();
            band.Fade = flow.Fade;
            band.FadeLength = FadeLength;
            band.color = HudColors.Band;
        }

        private void AddSlash(PillKind kind)
        {
            RectTransform rect = HudBuild.Child(Root, "Slash");
            rect.gameObject.AddComponent<Slash>().color = kind == PillKind.CheatAlert ? HudColors.CheatAmber : HudColors.Tagged;
            HudBuild.Size(rect.gameObject, SlashWidth, SlashHeight, SlashWidth, SlashHeight);
        }

        private void AddLabel(string text) =>
            HudBuild.Text(Root, "Label", LabelSize, HudColors.Dim, TextAlignmentOptions.MidlineLeft, Emphasis).text = text;

        private static TextAnchor Alignment(HudFlow flow)
        {
            if (flow.Fade == BandFade.OutBothWays) return TextAnchor.MiddleCenter;
            return flow.Mirrored ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
        }
    }
}
