// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using GorillaLocomotion;
using UnityEngine;
using UnityEngine.XR;
using Zetori.Base.Config;
using Zetori.GameCamera.Modes;
using Zetori.GameCamera.Vr.Preview;
using Zetori.Shared.Dynamics;
using Zetori.Shared.Vr;
using Zetori.UI.Loading;
using Zetori.UI.Sounds;

namespace Zetori.GameCamera.Vr
{
    internal sealed class VrCameraRig : IDisposable
    {
        private const float SummonWindow = 0.4f;
        private const float SummonDistance = 0.55f;
        private const float SummonDrop = 0.08f;
        private const float ArrivalSummonDelay = 1.5f;
        private const float TrackingNotStarted = -1f;
        private const float FieldOfViewStep = 5f;
        private const float MinimumFieldOfView = 10f;
        private const float MaximumFieldOfView = 130f;
        private const float HapticStrength = 0.2f;
        private const float HapticSeconds = 0.04f;
        private const float SaveHapticSeconds = 0.09f;
        private const float FollowerMoveRate = 4f;
        private const float FollowerTurnRate = 8f;
        private const float HeadTurnRate = 14f;
        private const float SmoothedHeadMoveRate = 14f;
        private const float SmoothedHeadTurnRate = 9f;
        private const float SmoothedHeadTrail = 0.005f;
        private const float SmoothedHeadTurnLimit = 4f;
        private const float ThirdPersonRate = 8f;
        private const float HandheldMoveRate = 18f;
        private const float HandheldTurnRate = 10f;
        private const float FilmingTurnRate = 6f;

        private readonly DoublePressDetector summonPress = new DoublePressDetector(SummonWindow);
        private readonly HandGrip grip = new HandGrip();
        private readonly VrCameraView view = new VrCameraView();
        private readonly VrCameraCosmetics cosmetics = new VrCameraCosmetics();
        private readonly PanelMotion motion = new PanelMotion();
        private readonly PopTransition opening = new PopTransition();
        private VrCameraModel? model;
        private bool deployed;
        private bool arrivalSummonHandled;
        private float trackingStartedAt = TrackingNotStarted;
        private bool arriving;
        private VrCameraMode? previousMode;
        private AudioListener? headsetListener;
        private bool listenerSearched;

        internal static bool HeadsetActive => XRSettings.isDeviceActive;

        internal static bool TabletToggled { get; private set; }

        private static VrCameraMode Mode
        {
            get => CasterConfig.VrMode.Value;
            set => CasterConfig.VrMode.Value = value;
        }

        private static bool CosmeticsShown => CasterConfig.VrFirstPersonCosmetics.Value;

        private bool TabletVisible => deployed && Mode != VrCameraMode.Follower;
        private bool TabletInteractive => TabletVisible && opening.Opened;

        internal bool HeadsetHearsGame
        {
            get
            {
                GorillaTagger? tagger = GorillaTagger.Instance;
                if (!listenerSearched && tagger != null && tagger.mainCamera != null)
                {
                    headsetListener = tagger.mainCamera.GetComponentInChildren<AudioListener>();
                    listenerSearched = true;
                }
                return headsetListener != null && headsetListener.enabled;
            }
        }

        internal void Tick(CameraWrapper output)
        {
            if (LoadingScreen.Showing) return;
            GorillaTagger? tagger = GorillaTagger.Instance;
            GTPlayer? player = GTPlayer.Instance;
            ControllerInputPoller? input = ControllerInputPoller.instance;
            if (tagger == null || player == null || input == null || tagger.offlineVRRig == null) return;

            float scale = player.scale;
            float now = Time.unscaledTime;
            float deltaTime = Time.unscaledDeltaTime;
            if (VrPreview.Active) VrPreview.Sync(grip);
            else grip.Sync(tagger, input);
            Pose head = HeadView.Eyes(tagger.offlineVRRig);

            if (VrCameraDirector.TryTakeDismissal() && TabletVisible) Dismiss(tagger);
            if (VrCameraDirector.TryTakeSummon()) SummonOnRequest(tagger, output, head, scale);
            if (summonPress.Update(input.rightControllerPrimaryButton, now)) ToggleTablet(tagger, output, head, scale);
            else SummonOnArrival(tagger, output, head, scale, now);
            if (VrCameraDirector.TryTakePlacement(out Pose spot)) Place(tagger, output, spot);
            DeployFollowerOnSelection(tagger, output, head, scale);
            if (model != null) UpdateTablet(tagger, model, head, scale, now, deltaTime);
            if (model != null && TabletInteractive) model.OfferToPreview();
            VrCameraDirector.TabletPose = model != null && TabletInteractive ? new Pose(model.Root.position, model.Root.rotation) : (Pose?)null;

            Transform? trackingSpace = tagger.mainCamera != null ? tagger.mainCamera.transform.parent : null;
            AimView(head, trackingSpace, player.headCollider.transform.parent, scale, deltaTime);
            output.SetPose(view.Position, view.Rotation);
            cosmetics.Apply(output.Camera, Mode == VrCameraMode.FirstPerson, CosmeticsShown);
            if (model != null && !opening.Closed)
            {
                float viewerDistance = Vector3.Distance(head.position, model.Root.position);
                model.UpdatePreview(view.Position, view.Rotation, CameraManager.fieldOfView, output.Camera.cullingMask, viewerDistance, scale);
            }
        }

        internal bool Prepare(CameraWrapper output)
        {
            if (model != null)
            {
                model.Hide();
                return true;
            }
            model = VrCameraModel.Create(output.Camera);
            model.WarmPreview(output.Transform);
            return false;
        }

        internal void PutAway()
        {
            VrCameraDirector.TabletPose = null;
            cosmetics.Restore();
            deployed = false;
            arrivalSummonHandled = false;
            grip.Release();
            view.Invalidate();
            if (model != null) CloseTablet(model, Time.unscaledDeltaTime);
        }

        private void CloseTablet(VrCameraModel camera, float deltaTime)
        {
            GTPlayer? player = GTPlayer.Instance;
            float scale = player != null ? player.scale : 1f;
            camera.RelaxButtons(deltaTime);
            StepOpening(camera, false, scale, deltaTime);
            camera.UpdateEffects(deltaTime);
        }

        private void SummonOnArrival(GorillaTagger tagger, CameraWrapper output, Pose head, float scale, float now)
        {
            if (arrivalSummonHandled || tagger.mainCamera == null) return;
            if (trackingStartedAt == TrackingNotStarted)
            {
                if (tagger.mainCamera.transform.localPosition != Vector3.zero) trackingStartedAt = now;
                return;
            }
            if (now - trackingStartedAt < ArrivalSummonDelay) return;
            arrivalSummonHandled = true;
            Summon(tagger, output, head, scale);
        }

        private void SummonOnRequest(GorillaTagger tagger, CameraWrapper output, Pose head, float scale)
        {
            arrivalSummonHandled = true;
            Summon(tagger, output, head, scale);
            InteractionSounds.Play(InteractionCue.Open);
        }

        private void ToggleTablet(GorillaTagger tagger, CameraWrapper output, Pose head, float scale)
        {
            arrivalSummonHandled = true;
            TabletToggled = true;
            if (TabletVisible) Dismiss(tagger);
            else SummonOnRequest(tagger, output, head, scale);
        }

        private void Dismiss(GorillaTagger tagger)
        {
            deployed = false;
            grip.Release();
            view.Invalidate();
            Vibrate(tagger, false);
            InteractionSounds.Play(InteractionCue.Close);
        }

        private void UpdateTablet(GorillaTagger tagger, VrCameraModel camera, Pose head, float scale, float now, float deltaTime)
        {
            camera.SetMode(Mode);
            if (TabletInteractive)
            {
                UpdateGrab(tagger, camera);
                UpdateButtons(tagger, camera, now, deltaTime);
                camera.SetMode(Mode);
            }
            else camera.RelaxButtons(deltaTime);
            camera.SetSwitches(CosmeticsShown, CasterConfig.VrRollLock.Value, CasterConfig.VrSmoothing.Value);
            bool visible = TabletVisible;
            if (!visible) grip.Release();
            StepOpening(camera, visible, scale, deltaTime);
            if (!visible || opening.Opened) arriving = false;
            if (visible) FilmSubject(camera, deltaTime);
            MoveFollower(camera, head, scale, deltaTime);
            camera.ShowFieldOfView(CameraManager.fieldOfView);
            camera.UpdateEffects(deltaTime);
            camera.SetAccent(UI.ColorSpace.Current.Color);
        }

        private void StepOpening(VrCameraModel camera, bool visible, float scale, float deltaTime)
        {
            if (visible != opening.Open) motion.Kick(visible ? PanelMotion.OpenKick : PanelMotion.CloseKick);
            opening.Step(visible, deltaTime);
            motion.Tick(deltaTime, Vector2.zero, false);
            camera.SetScale(scale * opening.Scale, motion.Scale);
            if (opening.Closed) camera.Hide();
            else camera.Show();
        }

        private void Summon(GorillaTagger tagger, CameraWrapper output, Pose head, float scale)
        {
            if (Mode == VrCameraMode.Follower) Mode = VrCameraMode.Handheld;
            Deploy(tagger, output, head, scale);
        }

        private void DeployFollowerOnSelection(GorillaTagger tagger, CameraWrapper output, Pose head, float scale)
        {
            VrCameraMode mode = Mode;
            bool chosen = mode == VrCameraMode.Follower && previousMode != VrCameraMode.Follower;
            previousMode = mode;
            if (!chosen || deployed) return;
            arrivalSummonHandled = true;
            Deploy(tagger, output, head, scale);
        }

        private void Deploy(GorillaTagger tagger, CameraWrapper output, Pose head, float scale)
        {
            model ??= VrCameraModel.Create(output.Camera);
            if (!TabletVisible) opening.Reset();
            deployed = true;
            arriving = true;
            grip.Release();
            Vector3 position = head.position
                + VrCameraShots.FlatForward(head.rotation) * (SummonDistance * scale)
                + Vector3.down * (SummonDrop * scale);
            model.Root.SetPositionAndRotation(position, VrCameraShots.LookAt(head.position, position, head.rotation));
            view.Invalidate();
            Vibrate(tagger, false);
        }

        private void Place(GorillaTagger tagger, CameraWrapper output, Pose spot)
        {
            model ??= VrCameraModel.Create(output.Camera);
            if (!TabletVisible) opening.Reset();
            arrivalSummonHandled = true;
            deployed = true;
            arriving = false;
            grip.Release();
            if (Mode != VrCameraMode.Handheld) Mode = VrCameraMode.Handheld;
            model.Root.SetPositionAndRotation(spot.position, spot.rotation);
            view.Invalidate();
            Vibrate(tagger, false);
        }

        private void FilmSubject(VrCameraModel camera, float deltaTime)
        {
            VRRig? subject = VrCameraDirector.Subject;
            if (subject == null || grip.Holder != null || Mode != VrCameraMode.Handheld || !opening.Opened) return;
            Transform root = camera.Root;
            Transform lens = camera.Lens;
            Quaternion lensOffset = Quaternion.Inverse(root.rotation) * lens.rotation;
            Quaternion aim = VrCameraShots.LookAt(lens.position, HeadView.Eyes(subject).position, lens.rotation);
            Quaternion goal = aim * Quaternion.Inverse(lensOffset);
            root.rotation = Quaternion.Slerp(root.rotation, goal, VrCameraView.Blend(FilmingTurnRate, deltaTime));
        }

        private void UpdateGrab(GorillaTagger tagger, VrCameraModel camera)
        {
            VrHand? tookHold = grip.Hold(camera);
            if (tookHold == null) return;
            Vibrate(tagger, tookHold.IsLeft);
            InteractionSounds.Play(InteractionCue.Grab);
            motion.Kick(PanelMotion.GrabKick);
        }

        private void UpdateButtons(GorillaTagger tagger, VrCameraModel camera, float now, float deltaTime)
        {
            VrHand? savingHand = PressingHand(camera.SaveSpotButton, now, deltaTime);
            if (savingHand != null)
            {
                bool saved = CameraSpots.Add(new Pose(camera.Root.position, camera.Root.rotation));
                if (saved) Vibrate(tagger, savingHand.IsLeft, SaveHapticSeconds);
                InteractionSounds.Play(saved ? InteractionCue.Confirm : InteractionCue.Tap);
            }
            if (Pressed(tagger, camera.FieldOfViewDown, now, deltaTime))
            {
                ChangeFieldOfView(-FieldOfViewStep);
                camera.PunchScreen(-1f);
            }
            if (Pressed(tagger, camera.FieldOfViewUp, now, deltaTime))
            {
                ChangeFieldOfView(FieldOfViewStep);
                camera.PunchScreen(1f);
            }
            if (Pressed(tagger, camera.FlipButton, now, deltaTime) && Mode == VrCameraMode.Handheld)
            {
                camera.FlipLens();
                view.Invalidate();
            }
            UpdateSwitch(tagger, camera.CosmeticsButton, CasterConfig.VrFirstPersonCosmetics, now, deltaTime);
            UpdateSwitch(tagger, camera.RollLockButton, CasterConfig.VrRollLock, now, deltaTime);
            UpdateSwitch(tagger, camera.SmoothingButton, CasterConfig.VrSmoothing, now, deltaTime);
            VrCameraButton[] modeButtons = camera.ModeButtons;
            for (int i = 0; i < modeButtons.Length; i++)
                if (Pressed(tagger, modeButtons[i], now, deltaTime)) SelectMode((VrCameraMode)i);
        }

        private void UpdateSwitch(GorillaTagger tagger, VrCameraButton button, ConfigEntry<bool> setting, float now, float deltaTime)
        {
            if (Pressed(tagger, button, now, deltaTime) && Mode == VrCameraMode.FirstPerson) setting.Value = !setting.Value;
        }

        private void SelectMode(VrCameraMode mode)
        {
            if (Mode == mode) return;
            Mode = mode;
            view.Invalidate();
        }

        private static void Vibrate(GorillaTagger tagger, bool left, float seconds = HapticSeconds)
        {
            if (CasterConfig.InGamePanelHaptics.Value) tagger.StartVibration(left, HapticStrength, seconds);
        }

        private bool Pressed(GorillaTagger tagger, VrCameraButton button, float now, float deltaTime)
        {
            VrHand? hand = PressingHand(button, now, deltaTime);
            if (hand == null) return false;
            Vibrate(tagger, hand.IsLeft);
            InteractionSounds.Play(InteractionCue.Tap);
            return true;
        }

        private VrHand? PressingHand(VrCameraButton button, float now, float deltaTime)
        {
            VrHand? nearest = null;
            float proximity = float.PositiveInfinity;
            ConsiderFinger(grip.Left, button, ref nearest, ref proximity);
            ConsiderFinger(grip.Right, button, ref nearest, ref proximity);
            return button.Update(proximity, now, deltaTime) ? nearest : null;
        }

        private void ConsiderFinger(VrHand hand, VrCameraButton button, ref VrHand? nearest, ref float proximity)
        {
            if (hand == grip.Holder) return;
            float candidate = button.Proximity(hand.Finger.position);
            if (candidate >= proximity) return;
            proximity = candidate;
            nearest = hand;
        }

        private static void ChangeFieldOfView(float change) =>
            CameraManager.fieldOfView = Mathf.Clamp(CameraManager.fieldOfView + change, MinimumFieldOfView, MaximumFieldOfView);

        private void MoveFollower(VrCameraModel camera, Pose head, float scale, float deltaTime)
        {
            if (Mode != VrCameraMode.Follower || !deployed) return;
            Transform root = camera.Root;
            Pose target = VrCameraShots.Follower(root.position, head, scale);
            root.SetPositionAndRotation(
                Vector3.Lerp(root.position, target.position, VrCameraView.Blend(FollowerMoveRate, deltaTime)),
                Quaternion.Slerp(root.rotation, target.rotation, VrCameraView.Blend(FollowerTurnRate, deltaTime)));
        }

        private void AimView(Pose head, Transform? trackingSpace, Transform? playSpace, float scale, float deltaTime)
        {
            VrCameraMode mode = Mode;
            if (mode == VrCameraMode.ThirdPerson)
            {
                view.Step(VrCameraShots.ThirdPerson(head, scale), ThirdPersonRate, ThirdPersonRate, scale, deltaTime);
                return;
            }
            if (mode == VrCameraMode.FirstPerson || model == null || !deployed || arriving)
            {
                AimThroughEyes(head, trackingSpace, scale, deltaTime);
                return;
            }
            Pose lensPose = model.LensPose(scale);
            if (mode == VrCameraMode.Follower) view.Step(lensPose, 0f, 0f, scale, deltaTime);
            else view.Step(lensPose, HandheldMoveRate, HandheldTurnRate, scale, deltaTime, grip.Holder != null ? playSpace : null);
        }

        private void AimThroughEyes(Pose head, Transform? trackingSpace, float scale, float deltaTime)
        {
            Pose eyes = CasterConfig.VrRollLock.Value ? VrCameraShots.Level(head) : head;
            if (CasterConfig.VrSmoothing.Value)
                view.Step(eyes, SmoothedHeadMoveRate, SmoothedHeadTurnRate, scale, deltaTime, trackingSpace, SmoothedHeadTrail * scale, SmoothedHeadTurnLimit);
            else view.Step(eyes, 0f, HeadTurnRate, scale, deltaTime);
        }

        public void Dispose()
        {
            cosmetics.Restore();
            model?.Dispose();
            model = null;
        }
    }
}
