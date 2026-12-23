// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using GorillaLocomotion;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Photo;
using Zetori.GameCamera.Vr;
using Zetori.Player;
using Zetori.Replay;
using Zetori.Shared.Assets;
using Zetori.Shared.Dynamics;
using Zetori.Sky;
using Zetori.Sky.Rendering;
using Zetori.World;
using Zetori.Zfx.Grading;
using Zetori.Zfx.Looks;
using Zetori.Zfx.Rendering;

namespace Zetori.Zfx
{
    internal sealed class ZfxController : ObjectComponent
    {
        private const float GameSkyInterval = 4f;
        private const float GameSkyDistance = 240f;
        private const float EndlessSkyShare = 0.6f;
        private const float DefaultFocus = 4f;
        private const float FocusRate = 6f;
        private const float RainRate = 0.35f;
        private const float MistFloor = 2f;
        private const float DesktopTarget = 1f / 60f;
        private const float LowestHeadsetRate = 60f;

        private static readonly ZfxLook PlainLook = Plain();

        private readonly Dictionary<Camera, ZfxView> views = new Dictionary<Camera, ZfxView>();
        private readonly ZfxLook chosen = new ZfxLook();
        private readonly ZfxLook look = new ZfxLook();
        private readonly ZfxGovernor governor = new ZfxGovernor();
        private readonly SkyMapBaker gameSky = new SkyMapBaker();
        private GradeTexture? grade;
        private ZfxEnvironment environment;
        private Texture? gameSkyMap;
        private Camera? gameWindow;
        private float nextGameSky;
        private float focus = DefaultFocus;
        private float rain;
        private bool lookChanged = true;

        internal static ZfxQuality? ReducedTo { get; private set; }

        private static ZfxSettings Settings => CasterConfig.Zfx;

        protected override void Awake()
        {
            base.Awake();
            grade = new GradeTexture();
            foreach (ConfigEntry<float> control in Settings.Controls) WatchSetting(control, OnLookChanged);
            WatchSetting(Settings.Strength, OnLookChanged);
            WatchSetting(Settings.ScreenQuality, governor.Reset);
            WatchSetting(Settings.HeadsetQuality, governor.Reset);
            WatchSetting(Settings.Enabled, ForgetHistory);
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        private void OnLookChanged() => lookChanged = true;

        private void ForgetHistory()
        {
            foreach (ZfxView view in views.Values) view.Forget();
            governor.Reset();
        }

        private void LateUpdate()
        {
            if (!Settings.Enabled.Value) return;
            try { Prepare(Time.unscaledDeltaTime); }
            catch (Exception e) { Log.ExceptionOnce("zfx-prepare", e, "Preparing ZFX failed"); }
        }

        private void Prepare(float deltaTime)
        {
            if (lookChanged)
            {
                lookChanged = false;
                Settings.Read(chosen);
                Blend(PlainLook, chosen, Settings.Strength.Value);
                grade!.Invalidate();
            }
            grade!.Tick(look);
            Govern(deltaTime);
            environment = Surroundings(deltaTime);
            Prune();
        }

        private void Blend(ZfxLook from, ZfxLook to, float amount)
        {
            for (int i = 0; i < ZfxControls.Count; i++)
            {
                var control = (ZfxControl)i;
                look[control] = Mathf.Lerp(from[control], to[control], amount);
            }
        }

        private static ZfxLook Plain()
        {
            var plain = new ZfxLook();
            foreach (ZfxControlInfo info in ZfxControls.All)
                if (!Shapes(info.Control)) plain[info.Control] = 0f;
            return plain;
        }

        private static bool Shapes(ZfxControl control) =>
            control is ZfxControl.Radius or ZfxControl.FogHeight or ZfxControl.FogSkyColor or ZfxControl.Roughness or ZfxControl.BloomThreshold
                or ZfxControl.BloomSpread or ZfxControl.ShadowHue or ZfxControl.HighlightHue;

        private void Govern(float deltaTime)
        {
            ZfxQuality wanted = WantedQuality(VrCameraRig.HeadsetActive);
            if (!Settings.KeepFrameRate.Value)
            {
                governor.Reset();
                ReducedTo = null;
                return;
            }
            governor.Observe(deltaTime, TargetFrame(), wanted);
            ZfxQuality limited = governor.Limit(wanted);
            ReducedTo = limited == wanted ? null : limited;
        }

        private static float TargetFrame() =>
            VrCameraRig.HeadsetActive ? 1f / Mathf.Max(LowestHeadsetRate, XRDevice.refreshRate) : DesktopTarget;

        private static ZfxQuality WantedQuality(bool headset) => headset ? Settings.HeadsetQuality.Value : Settings.ScreenQuality.Value;

        private ZfxEnvironment Surroundings(float deltaTime)
        {
            SkyLighting sky = SkyController.Lighting ?? GameSky();
            bool raining = TimeManager.TryReadEnvironment(out _, out bool wet) && wet && Settings.RainReacts.Value;
            rain = Mathf.MoveTowards(rain, raining ? 1f : 0f, RainRate * deltaTime);
            focus = Easing.Approach(focus, FocusDistance(), FocusRate, deltaTime);
            return new ZfxEnvironment
            {
                SkyMap = sky.Map,
                SkyRotation = sky.Rotation,
                SkyBrightness = sky.Brightness,
                SkyDistance = sky.Endless ? 0f : GameSkyDistance,
                SunDirection = sky.SunDirection,
                LightDirection = sky.LightDirection,
                SunColor = sky.SunColor.linear,
                SunVisibility = Mathf.Clamp01(sky.SunLight * (1f - rain * 0.7f)),
                FogColor = sky.Haze.linear,
                FogBase = FogFloor(),
                Rain = rain,
                FocusDistance = focus
            };
        }

        private SkyLighting GameSky()
        {
            if (Time.unscaledTime >= nextGameSky)
            {
                nextGameSky = Time.unscaledTime + GameSkyInterval;
                gameSkyMap = gameSky.BakeGameSky();
            }
            SkyMoment moment = TimeManager.TryReadEnvironment(out int slot, out _) ? SkyMoments.At(slot) : SkyMoment.Day;
            return GameSkyLight.At(moment, gameSkyMap);
        }

        private static float FogFloor()
        {
            GTPlayer? player = GTPlayer.Instance;
            return player != null ? Mathf.Min(player.transform.position.y, player.transform.position.y - MistFloor) : 0f;
        }

        private static float FocusDistance()
        {
            CameraWrapper? output = CameraManager.camera;
            if (output == null || !output.IsAlive) return DefaultFocus;
            Transform? subject = ReplaySession.Player is { } replay ? replay.Spectated?.Body : Subject()?.transform;
            if (subject == null) return DefaultFocus;
            return Mathf.Max(0.4f, Vector3.Distance(output.Transform.position, subject.position));
        }

        private static VRRig? Subject() => VrCameraRig.HeadsetActive ? VrCameraDirector.Subject : NetworkedPlayerManager.SelectedPlayer;

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (!Settings.Enabled.Value || grade == null || !grade.Ready) return;
            try { Render(camera); }
            catch (Exception e) { Log.ExceptionOnce("zfx-render", e, "Rendering ZFX failed"); }
        }

        private void Render(Camera camera)
        {
            bool headset = IsHeadset(camera);
            bool photo = !headset && PhotoCapture.Renders(camera);
            if (!headset && !photo && !IsWindow(camera)) return;
            if (headset ? !Settings.InHeadset.Value : !Settings.OnScreen.Value) return;
            if (photo && CasterConfig.PhotoBackground.Value != PhotoBackground.Scene) return;
            ZfxView? view = ViewFor(camera);
            if (view == null) return;
            ZfxEnvironment surroundings = environment;
            if (surroundings.SkyDistance <= 0f) surroundings.SkyDistance = camera.farClipPlane * EndlessSkyShare;
            ZfxQuality quality = photo ? ZfxQuality.Ultra : governor.Limit(WantedQuality(headset));
            view.Configure(look, quality, Settings.SmoothEdges.Value, headset, surroundings, grade!.Texture);
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(view);
        }

        private static bool IsHeadset(Camera camera)
        {
            GTPlayer? player = GTPlayer.Instance;
            return VrCameraRig.HeadsetActive && player != null && camera == player.mainCamera;
        }

        private bool IsWindow(Camera camera)
        {
            CameraWrapper? output = CameraManager.camera;
            if (output != null && output.IsAlive) return camera == output.Camera;
            if (gameWindow == null && CameraWrapper.IsShoulderCamera(camera)) gameWindow = camera;
            return camera == gameWindow;
        }

        private ZfxView? ViewFor(Camera camera)
        {
            if (views.TryGetValue(camera, out ZfxView? view)) return view;
            Shader? shader = ShaderLibrary.Find(ShaderLibrary.Zfx);
            if (shader == null) return null;
            view = new ZfxView(shader);
            views[camera] = view;
            return view;
        }

        private void Prune()
        {
            Camera? gone = null;
            foreach (Camera camera in views.Keys)
                if (camera == null) gone = camera;
            if (ReferenceEquals(gone, null)) return;
            views[gone].Dispose();
            views.Remove(gone);
        }

        protected override void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            foreach (ZfxView view in views.Values) view.Dispose();
            views.Clear();
            gameSky.Dispose();
            grade?.Dispose();
            grade = null;
            ReducedTo = null;
            base.OnDestroy();
        }
    }
}
