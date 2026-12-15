// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Onboarding;
using GorillaLocomotion;
using TMPro;
using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.Hud;
using Zetori.Replay;
using Zetori.UI.Loading;

namespace Zetori.UI.Tips
{
    internal sealed class HeadsetTip : ObjectComponent
    {
        private const string PanelLine = "Double-press X on your left controller to open Zetori";
        private const string TabletLine = "Double-press A on your right controller for the camera tablet";
        private const float Distance = 0.8f;
        private const float Height = -0.08f;
        private const float RowPitch = 0.04f;
        private const float FontSize = 0.2f;
        private readonly TipCadence cadence = new TipCadence();

        private static readonly Vector2 RowSize = new Vector2(1.2f, RowPitch);
        private static readonly Vector3 Position = new Vector3(0f, Height, Distance);

        private HeadsetText? text;

        protected override void Awake()
        {
            base.Awake();
            text = new HeadsetText($"_{PluginInfo.Name} Headset Tip", "Tip", RowSize, RowPitch, FontSize);
        }

        internal void LateUpdate()
        {
            try { Show(); }
            catch (Exception e) { Log.ExceptionOnce("headset-tip", e, "Showing the headset tip failed"); }
        }

        private void Show()
        {
            if (text == null) return;
            GTPlayer? player = GTPlayer.Instance;
            Camera? headset = player != null ? player.mainCamera : null;
            text.Headset = headset;
            float opacity = cadence.Opacity(Time.unscaledTime, headset != null && Eligible);
            if (headset == null || opacity <= 0f)
            {
                text.Hide();
                return;
            }
            Transform root = text.RootUnder(headset.transform);
            if (root.localPosition != Position) root.localPosition = Position;
            text.ApplyFont();
            int count = 0;
            SetRow(text, count++, PanelLine, opacity);
            if (CameraManager.ActiveMode == CameraMode.Camera) SetRow(text, count++, TabletLine, opacity);
            text.HideRowsFrom(count);
            text.Show();
        }

        private static bool Eligible =>
            !LoadingScreen.Showing && CasterConfig.ShowTips.Value && VrCameraRig.HeadsetActive && !ReplaySession.IsReplaying && !TipsSeen.InGamePanelOpened;

        private static void SetRow(HeadsetText text, int index, string line, float opacity)
        {
            TextMeshPro row = text.RowAt(index);
            if (row.text != line) row.text = line;
            row.alpha = opacity;
        }

        protected override void OnDestroy()
        {
            text?.Dispose();
            text = null;
            base.OnDestroy();
        }
    }
}
