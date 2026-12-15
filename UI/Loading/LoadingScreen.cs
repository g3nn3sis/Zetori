// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using FluxUI.Loading;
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
        private static HeadsetLoadingCard? headset;
        private static bool bothPressed;

        internal static bool Showing => !progress.Finished;

        internal static void Tick(float dt)
        {
            if (!Showing) return;
            LoadingSteps.Read(steps);
            progress.Tick(dt, LoadingStep.AllSettled(steps), ContinueRequested());
            if (Showing)
            {
                card ??= new LoadingCard(DesktopHost.Instance, $"v{PluginInfo.Version}", LoadingBackdrop.Create(LoadingCard.Width, LoadingCard.Height), Footer);
                if (VrCameraRig.HeadsetActive)
                {
                    try
                    {
                        headset ??= new HeadsetLoadingCard();
                        headset.Show(card.Backdrop, steps, progress.CanContinue);
                    }
                    catch (Exception e) { Log.ExceptionOnce("loading-headset", e, "Showing the headset loading card failed"); }
                }
                else headset?.Hide();
                return;
            }
            Close();
            Log.Info($"Loading screen closed: {string.Join(", ", steps.Select(step => $"{step.Name} {step.State}"))}.");
        }

        private static bool ContinueRequested()
        {
            ControllerInputPoller? input = ControllerInputPoller.instance;
            bool pressed = input != null && input.leftControllerPrimaryButton && input.rightControllerPrimaryButton;
            bool requested = pressed && !bothPressed;
            bothPressed = pressed;
            return progress.CanContinue && (requested || Keyboard.current?.enterKey.wasPressedThisFrame == true);
        }

        internal static void Draw() => card?.Draw(steps, progress.CanContinue, ColorSpace.Current.Color);

        internal static string Footer(IReadOnlyList<LoadingStep> steps, bool canContinue)
        {
            bool failed = false;
            for (int i = 0; i < steps.Count; i++)
            {
                if (!steps[i].Settled) return canContinue ? "Continue without waiting: press Enter or both VR primary buttons" : "Waiting for startup checks";
                failed |= steps[i].Failed;
            }
            return failed ? "Opening controls with limited services" : "Opening controls";
        }

        internal static void Close()
        {
            headset?.Dispose();
            headset = null;
            card?.Dispose();
            card = null;
        }
    }
}
