// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera.Feed;
using Zetori.GameCamera.Framing;
using Zetori.GameCamera.Modes;
using Zetori.GameCamera.Transitions;
using Zetori.GameCamera.Vr;
using Zetori.GameCamera.Vr.Preview;
using Zetori.Player;
using Zetori.Player.Movement;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.Shared;
using Zetori.UI.Loading;
using UnityEngine;

namespace Zetori.GameCamera
{
    internal sealed class CameraManager : ObjectComponent
    {
        private const float RetryInterval = 1f;

        internal static CameraWrapper? camera;
        internal static bool audioListener { get => CasterConfig.AudioListener.Value; set => CasterConfig.AudioListener.Value = value; }
        internal static float fieldOfView { get => CasterConfig.FieldOfView.Value; set => CasterConfig.FieldOfView.Value = value; }
        internal static float nearClipPlane { get => CasterConfig.NearClipPlane.Value; set => CasterConfig.NearClipPlane.Value = value; }
        internal static CameraMode mode { get => CasterConfig.ActiveCameraMode.Value; set => CasterConfig.ActiveCameraMode.Value = value; }

        internal static bool RunsSpectator { get; private set; }

        internal static float ShotFieldOfView { get; private set; }

        internal static CameraShotView? HiddenShot { get; private set; }

        internal static Action<CameraWrapper>? Takeover { get; set; }

        private float nextAttempt;
        private CameraMode? runningMode;
        private VrCameraRig? vrRig;
        private readonly TransitionStage transitions = new TransitionStage();
        private readonly PreviewEyes previewEyes = new PreviewEyes();
        private readonly FramingStage framing = new FramingStage();

        internal void LateUpdate()
        {
            RunsSpectator = false;
            if (!VrPreview.Active) HiddenShot = null;
            LimitDesktopControls();
            if (!EnsureCamera()) return;
            previewEyes.Restore();
            if (LoadingScreen.Showing) PrepareVrCamera(camera!);
            bool listens = audioListener && !HeadsetHearsGame;
            if (Takeover != null)
            {
                PutVrCameraAway();
                transitions.Reset();
                framing.Reset();
                camera!.Apply(fieldOfView, nearClipPlane, listens);
                Takeover(camera);
                return;
            }
            if (VrPreview.Active)
            {
                PreviewVr(camera!, listens);
                return;
            }
            if (RunsVrCamera)
            {
                RunVr(camera!, listens);
                Frame(camera!);
                return;
            }
            PutVrCameraAway();
            camera!.Apply(fieldOfView, nearClipPlane, listens);
            bool transitioning = TransitionStage.Wanted;
            if (!transitioning) transitions.Reset();
            else if (runningMode == ActiveMode) transitions.Restore(camera);
            SwitchMode(camera);
            if (transitioning && transitions.Changes(SourceKey())) SpectatorCamera.SnapNext();
            RunMode(camera);
            if (transitioning) ApplyTransitions(camera);
            Frame(camera);
            if (VrPreview.TabletActive) HiddenShot = CameraShotView.Of(camera);
        }

        private void PreviewVr(CameraWrapper output, bool listens)
        {
            if (ActiveMode == CameraMode.Camera)
            {
                RunVr(output, listens);
                HiddenShot = CameraShotView.Of(output);
            }
            else
            {
                PutVrCameraAway();
                if (CameraFeed.WantsHiddenShot && ActiveMode != CameraMode.Freecam) RunHidden(output, listens);
                else
                {
                    LeaveDesktopMode();
                    HiddenShot = null;
                }
            }
            framing.Reset();
            previewEyes.Show(output, listens);
            ShotFieldOfView = output.Camera.fieldOfView;
        }

        private void RunHidden(CameraWrapper output, bool listens)
        {
            transitions.Reset();
            output.Apply(fieldOfView, nearClipPlane, listens);
            if (HiddenShot is { } last) output.SetPose(last.Pose.position, last.Pose.rotation);
            SwitchMode(output);
            RunMode(output);
            HiddenShot = CameraShotView.Of(output);
        }

        private void Frame(CameraWrapper output)
        {
            ShotFieldOfView = output.Camera.fieldOfView;
            if (LoadingScreen.Showing) return;
            FramingStage.ReadKeys();
            try { framing.Apply(output, FramingSubject(), Time.unscaledDeltaTime); }
            catch (Exception e) { Log.ExceptionOnce("camera-framing", e, "Framing the camera failed"); }
        }

        private Vector3? FramingSubject()
        {
            if (runningMode == CameraMode.Web && WebCamera.SubjectPosition is { } watched) return watched;
            if (ReplaySession.Player is ReplayPlayer replay) return replay.Spectated?.Eyes.position;
            VRRig? selected = NetworkedPlayerManager.SelectedPlayer;
            if (selected == null) return null;
            return HeadView.Eyes(selected).position;
        }

        private void RunMode(CameraWrapper camera)
        {
            switch (runningMode)
            {
                case CameraMode.Default: RunDefault(camera); break;
                case CameraMode.Freecam: RunFreecam(camera); break;
                case CameraMode.Web: RunWeb(camera); break;
                case CameraMode.Path: RunPath(camera); break;
                default: RunSpectator(camera); break;
            }
        }

        private TransitionKey SourceKey()
        {
            ReplayPlayer? replay = ReplaySession.Player;
            bool spectating = runningMode == CameraMode.Spectator;
            int subject = 0;
            if (spectating && replay != null) subject = replay.Spectated?.Body.GetInstanceID() ?? 0;
            else if (spectating && NetworkedPlayerManager.SelectedPlayer is VRRig selected && selected != null) subject = selected.GetInstanceID();
            return new TransitionKey(
                (int)(runningMode ?? CameraMode.Default), subject, runningMode == CameraMode.Web ? WebCamera.ActiveNode : 0,
                spectating && SpectatorCamera.IsFirstPerson, replay != null,
                runningMode == CameraMode.Freecam ? FreecamCamera.Jumps : 0);
        }

        private void ApplyTransitions(CameraWrapper camera)
        {
            Vector3? pivot = runningMode == CameraMode.Spectator ? SpectatorCamera.Pivot : null;
            try { transitions.Apply(camera, SourceKey(), pivot, Time.unscaledDeltaTime); }
            catch (Exception e) { Log.ExceptionOnce("camera-transition", e, "Blending the camera failed"); }
        }

        private static bool RunsVrCamera => VrCameraRig.HeadsetActive && ActiveMode == CameraMode.Camera;

        internal static bool FilmsVrFirstPerson => RunsVrCamera && CasterConfig.VrMode.Value == VrCameraMode.FirstPerson;

        private bool HeadsetHearsGame
        {
            get
            {
                if (!VrCameraRig.HeadsetActive) return false;
                vrRig ??= new VrCameraRig();
                return vrRig.HeadsetHearsGame;
            }
        }

        private static bool FliesCamera => mode == CameraMode.Freecam || (mode == CameraMode.Web && WebCamera.Editing);

        private static void LimitDesktopControls()
        {
            bool inVr = VrCameraRig.HeadsetActive;
            if (inVr) LeaveFreecam();
            if (GorillaController.wasd && (inVr || FliesCamera)) GorillaController.wasd = false;
        }

        private static void LeaveFreecam()
        {
            if (mode == CameraMode.Freecam) mode = CameraMode.Spectator;
            if (ReplaySession.Player is ReplayPlayer { Freecam: true } replay) replay.Camera = CameraMode.Spectator;
        }

        internal static CameraMode ActiveMode => ReplaySession.Player is ReplayPlayer replay ? replay.Camera : mode;

        internal static void UseWeb()
        {
            if (ReplaySession.Player is ReplayPlayer replay) replay.Camera = CameraMode.Web;
            else mode = CameraMode.Web;
        }

        internal static void SummonVrCamera()
        {
            if (VrPreview.TabletActive)
            {
                VrPreview.CloseTablet();
                VrPreview.Toggle();
            }
            mode = CameraMode.Camera;
            VrCameraDirector.RequestSummon();
        }

        private void RunVr(CameraWrapper camera, bool listens)
        {
            LeaveDesktopMode();
            vrRig ??= new VrCameraRig();
            camera.Apply(fieldOfView, nearClipPlane, listens);
            try { vrRig.Tick(camera); }
            catch (Exception e) { Log.ExceptionOnce("vr-camera", e, "Updating the VR camera failed"); }
        }

        private void PrepareVrCamera(CameraWrapper output)
        {
            HeadsetPreparation preparation = HeadsetPreparation.Current;
            if (!preparation.Wants(VrCameraRig.HeadsetActive) || preparation.TabletReady) return;
            try
            {
                Stopwatch watch = StartupTiming.Begin();
                vrRig ??= new VrCameraRig();
                if (vrRig.Prepare(output)) preparation.MarkTabletReady();
                StartupTiming.Report("building the camera tablet", watch);
            }
            catch (Exception e)
            {
                preparation.Fail();
                Log.ExceptionOnce("vr-camera-prepare", e, "Preparing the VR camera failed");
            }
        }

        private void PutVrCameraAway()
        {
            if (LoadingScreen.Showing) return;
            try { vrRig?.PutAway(); }
            catch (Exception e) { Log.ExceptionOnce("vr-camera-put-away", e, "Putting away the VR camera failed"); }
        }

        private void LeaveDesktopMode()
        {
            if (runningMode == CameraMode.Freecam) FreecamCamera.Exit();
            if (runningMode == CameraMode.Web) WebCamera.Exit();
            runningMode = null;
            transitions.Reset();
        }

        private void SwitchMode(CameraWrapper camera)
        {
            CameraMode next = ActiveMode;
            if (runningMode == next) return;
            if (runningMode == CameraMode.Freecam) FreecamCamera.Exit();
            if (runningMode == CameraMode.Web) WebCamera.Exit();
            if (next == CameraMode.Freecam) FreecamCamera.Enter(camera);
            runningMode = next;
        }

        private static void RunDefault(CameraWrapper camera)
        {
            try { DefaultCamera.Run(camera); }
            catch (Exception e) { Log.ExceptionOnce("default-camera", e, "Moving the default camera failed"); }
        }

        private static void RunSpectator(CameraWrapper camera)
        {
            RunsSpectator = true;
            if (ReplaySession.Player is ReplayPlayer replay)
            {
                RunReplaySpectator(camera, replay);
                return;
            }
            VRRig? target = NetworkedPlayerManager.SelectedPlayer;
            if (target == null) return;
            try { SpectatorCamera.Run(camera, target); }
            catch (Exception e) { Log.ExceptionOnce("spectator-camera", e, "Moving the spectator camera failed"); }
        }

        private static void RunReplaySpectator(CameraWrapper camera, ReplayPlayer replay)
        {
            ReplayPuppet? target = replay.Spectated;
            if (target == null) return;
            try { SpectatorCamera.Run(camera, target.Body, target.Eyes); }
            catch (Exception e) { Log.ExceptionOnce("replay-camera", e, "Moving the replay camera failed"); }
        }

        private static void RunFreecam(CameraWrapper camera)
        {
            try { FreecamCamera.Run(camera); }
            catch (Exception e) { Log.ExceptionOnce("freecam-camera", e, "Moving the freecam camera failed"); }
        }

        private static void RunPath(CameraWrapper camera)
        {
            if (ReplaySession.Player is not ReplayPlayer replay)
            {
                RunSpectator(camera);
                return;
            }
            try { PathCamera.Run(camera, replay); }
            catch (Exception e) { Log.ExceptionOnce("path-camera", e, "Moving the camera along its path failed"); }
        }

        private static void RunWeb(CameraWrapper camera)
        {
            try { WebCamera.Run(camera); }
            catch (Exception e) { Log.ExceptionOnce("web-camera", e, "Moving the web camera failed"); }
        }

        private bool EnsureCamera()
        {
            if (camera != null && camera.IsAlive) return true;
            if (Time.unscaledTime < nextAttempt) return false;
            nextAttempt = Time.unscaledTime + RetryInterval;
            camera = CameraWrapper.TryCreate();
            if (camera == null)
            {
                Log.WarningOnce("camera-missing", "The game's shoulder camera was not found; retrying.");
                return false;
            }
            Log.Forget("camera-missing");
            Log.Info("Spectator camera ready.");
            transitions.Reset();
            framing.Reset();
            return true;
        }

        protected override void OnDestroy()
        {
            FreecamCamera.Exit();
            WebCamera.Exit();
            vrRig?.Dispose();
            vrRig = null;
            transitions.Dispose();
            framing.Dispose();
            RunsSpectator = false;
            previewEyes.Restore();
            camera?.HandBack();
            camera = null;
            base.OnDestroy();
        }
    }
}
