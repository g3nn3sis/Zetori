// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.Base;
using Zetori.GameCamera.Vr;

namespace Zetori.UI.Loading
{
    internal static class LoadingScreen
    {
        private static readonly LoadingProgress progress = new LoadingProgress();
        private static readonly LoadingStep[] steps = new LoadingStep[LoadingSteps.Count];
        private static LoadingCard? card;
        private static LoadingHeadsetView? headset;
        private static bool headsetUnavailable;
        private static bool gameReady;
        private static bool bothPressed;

        internal static bool Showing => !progress.Finished;

        internal static bool MayStartFeatures => gameReady || progress.Finished;

        internal static void Tick(float dt)
        {
            if (!Showing) return;
            LoadingSteps.Read(steps, gameReady);
            gameReady |= LoadingSteps.GameReady(steps);
            progress.Tick(dt, LoadingStep.AllSettled(steps), ContinueRequested(), LoadingStep.Completion(steps));
            if (Showing)
            {
                Present();
                return;
            }
            Close();
            Log.Info($"Loading screen closed: {string.Join(", ", steps.Select(step => $"{step.Name} {step.State}"))}.");
        }

        internal static void Follow(float dt)
        {
            if (headset == null) return;
            GTPlayer? player = GTPlayer.Instance;
            Camera? eyes = player != null && player.mainCamera != null ? player.mainCamera : Camera.main;
            if (eyes != null) headset.Follow(eyes, dt);
        }

        private static void Present()
        {
            if (VrCameraRig.HeadsetActive && !headsetUnavailable)
            {
                if (headset == null)
                {
                    card?.Dispose();
                    card = null;
                    headset = LoadingHeadsetView.TryCreate($"v{PluginInfo.Version}", LoadingBackdrop.Create(LoadingCard.Width, LoadingCard.Height));
                    headsetUnavailable = headset == null;
                }
                headset?.Show(steps, Footer(steps, progress.CanContinue), progress.Shown);
                if (headset != null) return;
            }
            card ??= new LoadingCard(DesktopHost.Instance, $"v{PluginInfo.Version}", LoadingBackdrop.Create(LoadingCard.Width, LoadingCard.Height), Footer);
        }

        private static bool ContinueRequested()
        {
            ControllerInputPoller? input = ControllerInputPoller.instance;
            bool pressed = input != null && input.leftControllerPrimaryButton && input.rightControllerPrimaryButton;
            bool requested = pressed && !bothPressed;
            bothPressed = pressed;
            return progress.CanContinue && (requested || Keyboard.current?.enterKey.wasPressedThisFrame == true);
        }

        internal static void Draw() => card?.Draw(steps, progress.CanContinue, progress.Shown);

        internal static string Footer(IReadOnlyList<LoadingStep> steps, bool canContinue)
        {
            bool failed = false;
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i].Blocking && !steps[i].Settled)
                    return canContinue ? "Continue without waiting: press Enter or both VR primary buttons" : steps[i].State;
                failed |= steps[i].Failed;
            }
            return failed ? "Opening controls with limited services" : "Opening controls";
        }

        internal static void Close()
        {
            card?.Dispose();
            card = null;
            headset?.Dispose();
            headset = null;
        }
    }
}
