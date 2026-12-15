// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using Zetori.Base;
using Zetori.UI.Icons;
using Zetori.UI.InGame;
using Zetori.UI.InGame.Visuals;

namespace Zetori.GameCamera.Vr
{
    internal sealed class VrCameraFace
    {
        internal const float HeaderRow = 0.141f;

        private const float BrandIconAcross = -0.194f;
        private const float BrandIconSize = 0.026f;
        private const float BrandLeft = -0.176f;
        private const float BrandRight = -0.030f;
        private const float BrandBoxHeight = 0.03f;
        private const float BrandFontSize = 0.31f;
        private const string BrandDetail = "CAMERA";
        private const float ReadoutAcross = 0.1405f;
        private const float ReadoutFontSize = 0.19f;
        private const float UpperRuleRow = 0.1225f;
        private const float LowerRuleRow = -0.070f;
        private const int RuleSegments = 8;

        private static readonly Vector2 BrandIconCenter = new Vector2(BrandIconAcross, HeaderRow);
        private static readonly Vector2 ReadoutBox = new Vector2(0.066f, 0.025f);

        private readonly Material brandIcon;
        private readonly TextMeshPro readout;
        private readonly Material[] rules = new Material[RuleSegments * 2];
        private readonly Vector2[] ruleCenters = new Vector2[RuleSegments * 2];
        private int? shownFieldOfView;

        internal VrCameraFace(InGameModel shell)
        {
            brandIcon = shell.CreateMaterial(InGameTheme.TextColor);
            VrCameraDrawing.Icon(shell, IconGlyph.Zetori, shell.Root, OnFace(BrandIconCenter), BrandIconSize, brandIcon);
            var brandCenter = new Vector2((BrandLeft + BrandRight) * 0.5f, HeaderRow);
            var brandBox = new Vector2(BrandRight - BrandLeft, BrandBoxHeight);
            TextMeshPro brand = VrCameraDrawing.Text(shell, "brand", shell.Root, OnFace(brandCenter), brandBox, BrandFontSize, TextAlignmentOptions.Left);
            brand.fontStyle = FontStyles.Bold;
            brand.text = InGameTheme.BrandMarkup(PluginInfo.Name.ToUpperInvariant(), BrandDetail);
            var readoutCenter = new Vector2(ReadoutAcross, HeaderRow);
            readout = VrCameraDrawing.Text(shell, "field of view", shell.Root, OnFace(readoutCenter), ReadoutBox, ReadoutFontSize, TextAlignmentOptions.Center);
            readout.color = InGameTheme.LabelColor;
            AddRule(shell, 0, UpperRuleRow);
            AddRule(shell, RuleSegments, LowerRuleRow);
        }

        internal void ShowFieldOfView(float fieldOfView)
        {
            int rounded = Mathf.RoundToInt(fieldOfView);
            if (shownFieldOfView == rounded) return;
            shownFieldOfView = rounded;
            readout.text = $"FOV {rounded}°";
        }

        internal void Paint(Color accent)
        {
            VrCameraDrawing.Paint(brandIcon, InGameTheme.LiftedIcon(InGameTheme.AccentAt(BrandIconCenter, accent, Zetori.UI.Gradients.PanelGradient.Ramp)));
            for (int i = 0; i < rules.Length; i++)
                VrCameraDrawing.Paint(rules[i], Color.Lerp(InGameModel.FaceColor, InGameTheme.AccentAt(ruleCenters[i], accent, Zetori.UI.Gradients.PanelGradient.Ramp), InGameTheme.RuleTint));
        }

        private static Vector3 OnFace(Vector2 center) => new Vector3(center.x, center.y, InGameMetrics.TextDepth);

        private void AddRule(InGameModel shell, int first, float row)
        {
            float segment = (InGameMetrics.Right - InGameMetrics.Left) / RuleSegments;
            var size = new Vector2(segment, InGameTheme.RuleThickness);
            for (int i = 0; i < RuleSegments; i++)
            {
                var center = new Vector2(InGameMetrics.Left + segment * (i + 0.5f), row);
                Material material = shell.CreateMaterial(InGameModel.FaceColor);
                VrCameraDrawing.Quad(shell, "rule", shell.Root, new Vector3(center.x, center.y, InGameMetrics.QuadDepth), size, material);
                rules[first + i] = material;
                ruleCenters[first + i] = center;
            }
        }
    }
}
