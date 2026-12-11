// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Player.Rig;
using TMPro;
using UnityEngine;

namespace Zetori.Hud.Styles.Broadcast
{
    internal sealed class BroadcastPill : Pill
    {
        private const float PillHeight = 36f;
        private const float FadeLength = 48f;
        private const float Spacing = 8f;
        private const float LabelGap = 16f;
        private const float SlashWidth = 36f;
        private const float SlashHeight = 24f;
        private const float LabelSize = 14f;
        private const float ValueSize = 22f;
        private const float DistanceSize = 17f;
        private const float AlertSize = 20f;
        private const FontStyles Emphasis = FontStyles.Bold | FontStyles.Italic;

        private readonly TextMeshProUGUI value;
        private Slant? slash;

        internal BroadcastPill(PillKind kind, Transform parent, HudFlow flow) : base(HudBuild.Child(parent, "Pill"))
        {
            GameObject root = Root.gameObject;
            HudBuild.Row(root, new RectOffset(14, 14, 4, 4), kind == PillKind.ClosestLava ? LabelGap : Spacing, Alignment(flow), false);
            HudBuild.Fit(root, true, true);
            HudBuild.Size(root, -1f, PillHeight, -1f, PillHeight);
            AddBand(flow);
            if (!flow.Mirrored && HasSlash(kind)) AddSlash(kind);
            if (kind == PillKind.ClosestLava) AddLabel("CLOSEST LAVA");
            value = HudBuild.Text(Root, "Value", ValueSizeOf(kind), Color.white, TextAlignmentOptions.MidlineLeft, Emphasis);
            if (kind == PillKind.ClosestLava) value.text = "0.0m";
            if (kind == PillKind.KillFeed) AddLabel("TAGGED");
            if (flow.Mirrored && HasSlash(kind)) AddSlash(kind);
        }

        internal override float Height => PillHeight;

        internal override void Paint(RigSkin? skin)
        {
            if (slash == null) return;
            slash.Texture = skin?.Texture;
            Color tint = skin?.Tint ?? HudColors.Tagged;
            if (slash.color != tint) slash.color = tint;
        }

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
            slash = rect.gameObject.AddComponent<Slant>();
            slash.color = kind == PillKind.CheatAlert ? HudColors.CheatAmber : HudColors.Tagged;
            HudBuild.Size(rect.gameObject, SlashWidth, SlashHeight, SlashWidth, SlashHeight);
        }

        private static float ValueSizeOf(PillKind kind) => kind switch
        {
            PillKind.ClosestLava => DistanceSize,
            PillKind.CheatAlert => AlertSize,
            _ => ValueSize
        };

        private static bool HasSlash(PillKind kind) => kind != PillKind.ClosestLava;

        private void AddLabel(string text) =>
            HudBuild.Text(Root, "Label", LabelSize, HudColors.Dim, TextAlignmentOptions.MidlineLeft, Emphasis).text = text;

        private static TextAnchor Alignment(HudFlow flow)
        {
            if (flow.Fade == BandFade.OutBothWays) return TextAnchor.MiddleCenter;
            return flow.Mirrored ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
        }
    }
}
