// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.FunFeatures;

namespace Zetori.UI.Panels
{
    internal static class FunPanel
    {
        internal static void Draw(IPanelSurface panel)
        {
            panel.Label(FunPose.Status);
            if (panel.Fold("Body")) panel.Indented(() => DrawBody(panel));
            if (panel.Fold("Limbs")) panel.Indented(() => DrawLimbs(panel));
            CasterConfig.FunSpeed.Value = panel.Slider("Speed", CasterConfig.FunSpeed.Value, 0.25f, 3f, "F2", "x");
            panel.Hint(CasterConfig.FunSpeed);
            panel.Button("Stop All", FunPose.StopAll, FunPose.AnyOn);
            panel.Hint("Turn every effect off.");
        }

        private static void DrawBody(IPanelSurface panel)
        {
            DrawEffect(panel, FunEffect.UpsideDown, "Upside Down");
            DrawEffect(panel, FunEffect.LieFlat, "Lie Flat");
            DrawEffect(panel, FunEffect.Spin, "Spin");
            DrawEffect(panel, FunEffect.Tumble, "Tumble");
        }

        private static void DrawLimbs(IPanelSurface panel)
        {
            DrawEffect(panel, FunEffect.SpinningHead, "Spinning Head");
            DrawEffect(panel, FunEffect.UpsideDownHead, "Upside-Down Head");
            DrawEffect(panel, FunEffect.HelicopterArms, "Helicopter Arms");
            DrawEffect(panel, FunEffect.TPose, "T-Pose");
            DrawEffect(panel, FunEffect.ZombieArms, "Zombie Arms");
        }

        private static void DrawEffect(IPanelSurface panel, FunEffect effect, string label)
        {
            bool on = FunPose.IsOn(effect);
            bool chosen = panel.Toggle(label, on, interactable: FunPose.Available);
            if (chosen != on) FunPose.Set(effect, chosen);
            panel.Hint(FunPose.Setting(effect));
        }
    }
}
