// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;
using UnityEngine.XR;
using Zetori.Base.Config;
using Zetori.GameCamera.Modes;
using Zetori.Shared.Dynamics;
using Zetori.Shared.Vr;

namespace Zetori.GameCamera.Vr
{
    internal sealed class VrCameraRig : IDisposable
    {
        private const float SummonWindow = 0.4f;
        private const float SummonDistance = 0.55f;
        private const float SummonDrop = 0.08f;
        private const float ArrivalSummonDelay = 1.5f;
        private const float TrackingNotStarted = -1f;
        private const float RiseSeconds = 0.65f;
        private const float FadeInSeconds = 0.4f;
        private const float FadeOutSeconds = 0.3f;
        private const float GroundProbeDistance = 3f;
        private const float BuriedDepth = 0.16f;
        private const float RiseWithoutGround = 1.2f;
        private const float FieldOfViewStep = 5f;
        private const float MinimumFieldOfView = 10f;
        private const float MaximumFieldOfView = 130f;
        private const float HapticStrength = 0.2f;
        private const float HapticSeconds = 0.04f;
        private const float LandingHapticStrength = 0.1f;
        private const float LandingHapticSeconds = 0.05f;
        private const float ScreenOnSeconds = 0.55f;
        private const float ScreenOffSeconds = 0.3f;
        private const float PopStartScale = 0.85f;
        private const float SinkDepth = 0.1f;
        private const float FollowerMoveRate = 4f;
        private const float FollowerTurnRate = 8f;
        private const float HeadTurnRate = 14f;
        private const float ThirdPersonRate = 8f;
        private const float HandheldMoveRate = 18f;
        private const float HandheldTurnRate = 10f;
        private const float FilmingTurnRate = 6f;

        private readonly DoublePressDetector summonPress = new DoublePressDetector(SummonWindow);
        private readonly HandGrip grip = new HandGrip();
        private readonly VrCameraView view = new VrCameraView();
        private readonly VrCameraCosmetics cosmetics = new VrCameraCosmetics();
        private readonly UI.PanelMotion motion = new UI.PanelMotion();
        private VrCameraModel? model;
        private bool deployed;
        private bool arrivalSummonHandled;
        private float trackingStartedAt = TrackingNotStarted;
        private float fade;
        private float riseProgress = 1f;
        private float screenPower;
        private float sinkApplied;
        private Vector3 riseStart;
        private Vector3 riseEnd;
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

        private static bool CosmeticsShown
        {
            get => CasterConfig.VrFirstPersonCosmetics.Value;
            set => CasterConfig.VrFirstPersonCosmetics.Value = value;
        }

        private bool TabletVisible => deployed && Mode != VrCameraMode.Follower;
        private bool TabletRisen => riseProgress >= 1f;
        private bool TabletInteractive => TabletVisible && TabletRisen && fade >= 1f;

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
            GorillaTagger? tagger = GorillaTagger.Instance;
            GTPlayer? player = GTPlayer.Instance;
            ControllerInputPoller? input = ControllerInputPoller.instance;
            if (tagger == null || player == null || input == null || tagger.offlineVRRig == null) return;

            float scale = player.scale;
            float now = Time.unscaledTime;
            float deltaTime = Time.unscaledDeltaTime;
            grip.Sync(tagger, input);
            Pose head = HeadView.Eyes(tagger.offlineVRRig);

            if (summonPress.Update(input.rightControllerPrimaryButton, now)) ToggleTablet(tagger, output, head, scale);
            else SummonOnArrival(tagger, output, head, scale, now);
            if (VrCameraDirector.TryTakePlacement(out Pose spot)) Place(tagger, output, spot);
            DeployFollowerOnSelection(tagger, output, head, scale);
            if (model != null) UpdateTablet(tagger, model, head, scale, now, deltaTime);
            VrCameraDirector.TabletPose = model != null && TabletInteractive ? new Pose(model.Root.position, model.Root.rotation) : (Pose?)null;

            AimView(head, player.headCollider.transform.parent, scale, deltaTime);
            output.SetPose(view.Position, view.Rotation);
            cosmetics.Apply(output.Camera, Mode == VrCameraMode.FirstPerson, CosmeticsShown);
            if (model != null && fade > 0f)
            {
                float viewerDistance = Vector3.Distance(head.position, model.Root.position);
                model.UpdatePreview(view.Position, view.Rotation, CameraManager.fieldOfView, output.Camera.cullingMask, viewerDistance, scale);
            }
        }

        internal void FadeAway()
        {
            VrCameraDirector.TabletPose = null;
            cosmetics.Restore();
            deployed = false;
            arrivalSummonHandled = false;
            grip.Release();
            FinishRise();
            view.Invalidate();
            if (model != null) FadeModel(model, Time.unscaledDeltaTime);
        }

        private void FadeModel(VrCameraModel camera, float deltaTime)
        {
            GTPlayer? player = GTPlayer.Instance;
            float scale = player != null ? player.scale : 1f;
            StepScale(camera, scale, deltaTime);
            camera.RelaxButtons(deltaTime);
            StepFade(camera, false, deltaTime);
            StepEffects(camera, false, scale, deltaTime);
        }

        private void FinishRise()
        {
            if (model != null && !TabletRisen)
            {
                model.Root.position = riseEnd;
                sinkApplied = 0f;
            }
            riseProgress = 1f;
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

        private void ToggleTablet(GorillaTagger tagger, CameraWrapper output, Pose head, float scale)
        {
            arrivalSummonHandled = true;
            TabletToggled = true;
            if (TabletVisible) Dismiss(tagger);
            else Summon(tagger, output, head, scale);
        }

        private void Dismiss(GorillaTagger tagger)
        {
            deployed = false;
            grip.Release();
            view.Invalidate();
            motion.Kick(UI.PanelMotion.CloseKick);
            tagger.StartVibration(false, HapticStrength, HapticSeconds);
        }

        private void UpdateTablet(GorillaTagger tagger, VrCameraModel camera, Pose head, float scale, float now, float deltaTime)
        {
            StepScale(camera, scale, deltaTime);
            camera.SetAccent(UI.ColorSpace.Current.Color);
            camera.SetMode(Mode);
            if (TabletInteractive)
            {
                UpdateGrab(tagger, camera);
                UpdateButtons(tagger, camera, now, deltaTime);
                camera.SetMode(Mode);
            }
            else camera.RelaxButtons(deltaTime);
            camera.SetCosmeticsShown(CosmeticsShown);
            bool visible = TabletVisible;
            if (!visible) grip.Release();
            if (visible && AdvanceRise(camera, deltaTime)) Land(tagger);
            if (visible) FilmSubject(camera, deltaTime);
            if (deployed && !visible) FinishRise();
            MoveFollower(camera, head, scale, deltaTime);
            StepFade(camera, visible, deltaTime);
            StepEffects(camera, visible, scale, deltaTime);
        }

        private void StepScale(VrCameraModel camera, float scale, float deltaTime)
        {
            motion.Tick(deltaTime, Vector2.zero, false);
            float pop = Easing.Lerp(PopStartScale, 1f, Easing.OutBack(fade));
            camera.SetScale(scale * pop, motion.Scale);
        }

        private void StepFade(VrCameraModel camera, bool visible, float deltaTime)
        {
            fade = Mathf.MoveTowards(fade, visible ? 1f : 0f, deltaTime / (visible ? FadeInSeconds : FadeOutSeconds));
            camera.SetFade(fade);
            if (fade > 0f) camera.Show();
            else camera.Hide();
        }

        private void StepEffects(VrCameraModel camera, bool visible, float scale, float deltaTime)
        {
            screenPower = Mathf.MoveTowards(screenPower, visible ? 1f : 0f, deltaTime / (visible ? ScreenOnSeconds : ScreenOffSeconds));
            camera.SetScreenPower(screenPower);
            StepSink(camera, scale);
            camera.UpdateEffects(deltaTime);
        }

        private void StepSink(VrCameraModel camera, float scale)
        {
            if (deployed || fade <= 0f)
            {
                sinkApplied = 0f;
                return;
            }
            float sink = SinkDepth * scale * (1f - fade);
            camera.Root.position += Vector3.down * (sink - sinkApplied);
            sinkApplied = sink;
        }

        private bool AdvanceRise(VrCameraModel camera, float deltaTime)
        {
            if (TabletRisen) return false;
            riseProgress = Mathf.Min(1f, riseProgress + deltaTime / RiseSeconds);
            float remaining = 1f - riseProgress;
            camera.Root.position = Vector3.Lerp(riseStart, riseEnd, 1f - remaining * remaining * remaining);
            return TabletRisen;
        }

        private void Land(GorillaTagger tagger)
        {
            motion.Kick(UI.PanelMotion.GrabKick);
            tagger.StartVibration(false, LandingHapticStrength, LandingHapticSeconds);
        }

        private static Vector3 RiseOrigin(Vector3 target, float scale)
        {
            bool grounded = Physics.Raycast(target, Vector3.down, out RaycastHit hit, GroundProbeDistance * scale, GTPlayer.LocomotionEnabledLayers, QueryTriggerInteraction.Ignore);
            return grounded
                ? hit.point + Vector3.down * (BuriedDepth * scale)
                : target + Vector3.down * (RiseWithoutGround * scale);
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
            bool wasVisible = TabletVisible;
            deployed = true;
            grip.Release();
            Vector3 position = head.position
                + VrCameraShots.FlatForward(head.rotation) * (SummonDistance * scale)
                + Vector3.down * (SummonDrop * scale);
            riseEnd = position;
            riseStart = RiseOrigin(position, scale);
            riseProgress = 0f;
            fade = 0f;
            screenPower = 0f;
            sinkApplied = 0f;
            if (!wasVisible) motion.Kick(UI.PanelMotion.OpenKick);
            model.Root.SetPositionAndRotation(riseStart, VrCameraShots.LookAt(head.position, position, head.rotation));
            view.Invalidate();
            tagger.StartVibration(false, HapticStrength, HapticSeconds);
        }

        private void Place(GorillaTagger tagger, CameraWrapper output, Pose spot)
        {
            model ??= VrCameraModel.Create(output.Camera);
            bool wasVisible = TabletVisible;
            arrivalSummonHandled = true;
            deployed = true;
            grip.Release();
            if (Mode != VrCameraMode.Handheld) Mode = VrCameraMode.Handheld;
            riseProgress = 1f;
            riseEnd = spot.position;
            screenPower = 0f;
            sinkApplied = 0f;
            if (!wasVisible) motion.Kick(UI.PanelMotion.OpenKick);
            model.Root.SetPositionAndRotation(spot.position, spot.rotation);
            view.Invalidate();
            tagger.StartVibration(false, HapticStrength, HapticSeconds);
        }

        private void FilmSubject(VrCameraModel camera, float deltaTime)
        {
            VRRig? subject = VrCameraDirector.Subject;
            if (subject == null || grip.Holder != null || Mode != VrCameraMode.Handheld || !TabletRisen) return;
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
            tagger.StartVibration(tookHold.IsLeft, HapticStrength, HapticSeconds);
            motion.Kick(UI.PanelMotion.GrabKick);
        }

        private void UpdateButtons(GorillaTagger tagger, VrCameraModel camera, float now, float deltaTime)
        {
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
            if (Pressed(tagger, camera.CosmeticsButton, now, deltaTime) && Mode == VrCameraMode.FirstPerson) CosmeticsShown = !CosmeticsShown;
            VrCameraButton[] modeButtons = camera.ModeButtons;
            for (int i = 0; i < modeButtons.Length; i++)
                if (Pressed(tagger, modeButtons[i], now, deltaTime)) SelectMode((VrCameraMode)i);
        }

        private void SelectMode(VrCameraMode mode)
        {
            if (Mode == mode) return;
            Mode = mode;
            view.Invalidate();
        }

        private bool Pressed(GorillaTagger tagger, VrCameraButton button, float now, float deltaTime)
        {
            VrHand? nearest = null;
            float proximity = float.PositiveInfinity;
            ConsiderFinger(grip.Left, button, ref nearest, ref proximity);
            ConsiderFinger(grip.Right, button, ref nearest, ref proximity);
            bool pressed = button.Update(proximity, now, deltaTime);
            if (pressed && nearest != null) tagger.StartVibration(nearest.IsLeft, HapticStrength, HapticSeconds);
            return pressed;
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

        private void AimView(Pose head, Transform? playSpace, float scale, float deltaTime)
        {
            VrCameraMode mode = Mode;
            if (mode == VrCameraMode.ThirdPerson)
            {
                view.Step(VrCameraShots.ThirdPerson(head, scale), ThirdPersonRate, ThirdPersonRate, scale, deltaTime);
                return;
            }
            if (mode == VrCameraMode.FirstPerson || model == null || !deployed || !TabletRisen)
            {
                view.Step(head, 0f, HeadTurnRate, scale, deltaTime);
                return;
            }
            Transform lens = model.Lens;
            var lensPose = new Pose(lens.position, lens.rotation);
            if (mode == VrCameraMode.Follower) view.Step(lensPose, 0f, 0f, scale, deltaTime);
            else view.Step(lensPose, HandheldMoveRate, HandheldTurnRate, scale, deltaTime, grip.Holder != null ? playSpace : null);
        }

        public void Dispose()
        {
            cosmetics.Restore();
            model?.Dispose();
            model = null;
        }
    }
}
