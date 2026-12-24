// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Shared.Vr;
using Zetori.UI;
using Zetori.UI.Loading;

namespace Zetori.GameCamera.Vr.Preview
{
    internal sealed class VrPreview : ObjectComponent
    {
        private static PreviewHand? hand;
        private static CameraMode? modeBefore;
        private static bool on;
        private static bool panelToggleRequested;
        private static int steppedFrame = -1;

        internal static bool Active => on && !VrCameraRig.HeadsetActive;

        internal static bool Pointing => Active && hand is { } used && (used.OnTarget || used.Gripping);

        private void Update()
        {
            if (LoadingScreen.Showing || VrCameraRig.HeadsetActive)
            {
                if (on) Leave();
                return;
            }
            if (CasterConfig.KeyPressed(CasterConfig.VrPreviewKey)) Toggle();
            if (CasterConfig.KeyPressed(CasterConfig.VrPreviewPanelKey)) TogglePanel();
            if (CasterConfig.KeyPressed(CasterConfig.VrPreviewCameraKey)) ToggleCamera();
        }

        internal static void Toggle()
        {
            if (on) Leave();
            else Enter();
        }

        internal static void TogglePanel()
        {
            Enter();
            panelToggleRequested = true;
        }

        internal static void ToggleCamera()
        {
            Enter();
            if (VrCameraDirector.TabletPose.HasValue) VrCameraDirector.RequestDismissal();
            else CameraManager.SummonVrCamera();
        }

        internal static bool TryTakePanelToggle()
        {
            bool requested = panelToggleRequested;
            panelToggleRequested = false;
            return requested && Active;
        }

        internal static void Offer(PreviewTarget target)
        {
            if (Active) hand?.Offer(target);
        }

        internal static void Sync(HandGrip grip)
        {
            hand ??= new PreviewHand();
            if (steppedFrame != Time.frameCount)
            {
                steppedFrame = Time.frameCount;
                Step(hand);
            }
            grip.Left.Sync(hand.Resting, hand.Resting, false);
            grip.Right.Sync(hand.Pointing, hand.Pointing, hand.Gripping);
        }

        private static void Step(PreviewHand used)
        {
            Mouse? mouse = Mouse.current;
            if (mouse == null || CameraManager.camera is not { IsAlive: true } view || mouse.rightButton.isPressed)
            {
                used.Rest();
                return;
            }
            Vector2 pointer = mouse.position.ReadValue();
            if (!used.Gripping && PanelOrchestrator.IsPointerOverPanel(pointer))
            {
                used.Rest();
                return;
            }
            used.Step(view.Camera.ScreenPointToRay(pointer), view.Transform.rotation, mouse.leftButton.isPressed, Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f));
        }

        private static void Enter()
        {
            if (on || VrCameraRig.HeadsetActive) return;
            on = true;
            modeBefore = CameraManager.mode;
            CameraManager.mode = CameraMode.Default;
            Log.Info("VR preview on.");
        }

        private static void Leave()
        {
            on = false;
            panelToggleRequested = false;
            hand?.Rest();
            if (modeBefore is { } mode) CameraManager.mode = mode;
            modeBefore = null;
            Log.Info("VR preview off.");
        }

        protected override void OnShutdown()
        {
            if (on) Leave();
        }

        protected override void OnDestroy()
        {
            hand?.Dispose();
            hand = null;
            base.OnDestroy();
        }
    }
}
