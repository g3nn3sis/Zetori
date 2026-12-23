// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using GorillaLocomotion;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Modes;
using Zetori.GameCamera.Vr;
using Zetori.Player;
using Zetori.Replay;
using Zetori.Shared.Assets;
using Zetori.Sky;
using Zetori.Sky.Rendering;
using Zetori.World;
using Zetori.Zfx.Cover;
using Zetori.Zfx.Grading;
using Zetori.Zfx.Lamps;
using Zetori.Zfx.Looks;
using Zetori.Zfx.Rendering;

namespace Zetori.Zfx
{
    internal sealed class ZfxController : ObjectComponent
    {
        private const float GameSkyInterval = 4f;
        private const float GameSkyDistance = 240f;
        private const float EndlessSkyShare = 0.6f;
        private const float FindsOwnFocus = 0f;
        private const float NearestFocus = 0.4f;
        private const float RainRate = 0.35f;
        private const float MistFloor = 2f;
        private const float DesktopTarget = 1f / 60f;
        private const float CloudSpeed = 1.6f;
        private const float CloudCycle = 4096f;
        private const int SkyCoverResolution = 1024;
        private const float LowestHeadsetRate = 60f;

        private static readonly ZfxLook PlainLook = Plain();

        private readonly Dictionary<Camera, ZfxView> views = new Dictionary<Camera, ZfxView>();
        private readonly ZfxLook chosen = new ZfxLook();
        private readonly ZfxLook look = new ZfxLook();
        private readonly ZfxGovernor governor = new ZfxGovernor();
        private readonly SkyMapBaker gameSky = new SkyMapBaker();
        private readonly CoverRefresh coverRefresh = new CoverRefresh();
        private readonly CoverSubjects coverSubjects = new CoverSubjects();
        private readonly ZfxPlayers players = new ZfxPlayers();
        private readonly CoverRefresh skyRefresh = new CoverRefresh();
        private readonly LampFinder lamps = new LampFinder();
        private CoverMap? cover;
        private CoverMap? skyCover;
        private GradeTexture? grade;
        private ZfxEnvironment environment;
        private Texture? gameSkyMap;
        private Camera? gameWindow;
        private Camera? shaken;
        private float nextGameSky;
        private float rain;
        private Vector2 cloudOffset;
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
            RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            ZoneManagement.OnZoneChange += OnZoneChange;
        }

        private void ForgetCover()
        {
            coverRefresh.Forget();
            skyRefresh.Forget();
            lamps.Forget();
        }

        private void OnLookChanged() => lookChanged = true;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ForgetCover();

        private void OnSceneUnloaded(Scene scene) => ForgetCover();

        private void OnZoneChange(ZoneData[] zones) => ForgetCover();

        private void ForgetHistory()
        {
            foreach (ZfxView view in views.Values) view.Forget();
            governor.Reset();
            ForgetCover();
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
            CoverWorld();
            LightLamps();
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
            float blown = CloudSpeed * CasterConfig.Sky.CloudDrift.Value * deltaTime;
            cloudOffset = new Vector2(Mathf.Repeat(cloudOffset.x + blown, CloudCycle), Mathf.Repeat(cloudOffset.y + blown * 0.4f, CloudCycle));
            players.Find();
            players.MarkNext();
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
                FocusDistance = FocusDistance(),
                Players = players.Places,
                PlayerCount = players.Count,
                PlayerMoves = players.Moves,
                Night = sky.Night,
                CloudOffset = cloudOffset,
                CloudShare = 1f - rain
            };
        }

        private bool NeedsCover => look.Uses(ZfxControl.LiveRays) || look.Uses(ZfxControl.WorldShadows) || look.Uses(ZfxControl.LeafGlow) || look.Uses(ZfxControl.SunDust);

        private void CoverWorld()
        {
            if (!NeedsCover && !look.Uses(ZfxControl.OwnLight)) return;
            if (!TryCoverCentre(out Vector3 centre, out ZfxQuality quality, out int layers)) return;
            if (look.Uses(ZfxControl.OwnLight) && Settings.RealSurfaces.Value) CoverSky(centre, layers);
            if (!NeedsCover || environment.SunVisibility <= ZfxView.LeastSunVisibility) return;
            Vector3 toward = environment.LightDirection;
            if (coverRefresh.Due(centre.x, centre.y, centre.z, toward.x, toward.y, toward.z, Time.unscaledTime))
            {
                cover ??= new CoverMap("Zetori ZFX Cover");
                DrawCover(cover, centre, toward, ZfxBudget.For(quality).CoverResolution, layers);
            }
            if (cover == null) return;
            environment.SunCover = cover.Texture;
            environment.SunCoverMatrix = cover.WorldToMap;
        }

        private void CoverSky(Vector3 centre, int layers)
        {
            if (skyRefresh.Due(centre.x, centre.y, centre.z, 0f, 1f, 0f, Time.unscaledTime))
            {
                skyCover ??= new CoverMap("Zetori ZFX Sky Cover");
                DrawCover(skyCover, centre, Vector3.up, SkyCoverResolution, layers);
            }
            if (skyCover == null) return;
            environment.SkyCover = skyCover.Texture;
            environment.SkyCoverMatrix = skyCover.WorldToMap;
        }

        private void LightLamps()
        {
            if (!look.Uses(ZfxControl.LampLight) || !TryCoverCentre(out Vector3 viewer, out _, out _)) return;
            lamps.Find(viewer);
            environment.Lamps = lamps.Board.Places;
            environment.LampColors = lamps.Board.Colors;
            environment.LampCount = lamps.Board.Count;
        }

        private bool TryCoverCentre(out Vector3 centre, out ZfxQuality quality, out int layers)
        {
            bool headset = VrCameraRig.HeadsetActive;
            centre = default;
            layers = 0;
            quality = governor.Limit(WantedQuality(headset));
            if (!Settings.OnScreen.Value && !(headset && Settings.InHeadset.Value)) return false;
            CameraWrapper? output = CameraManager.camera;
            if (Settings.OnScreen.Value && output != null && output.IsAlive)
            {
                centre = output.Transform.position;
                quality = governor.Limit(WantedQuality(false));
                layers = output.Camera.cullingMask;
                return true;
            }
            GTPlayer? player = GTPlayer.Instance;
            if (player == null || player.mainCamera == null) return false;
            centre = player.transform.position;
            layers = player.mainCamera.cullingMask;
            return true;
        }

        private void DrawCover(CoverMap map, Vector3 centre, Vector3 toward, int resolution, int layers)
        {
            try
            {
                map.Render(centre, toward, resolution, layers, coverSubjects.Gather());
            }
            catch (Exception e) { Log.ExceptionOnce("zfx-cover", e, "Drawing the ZFX cover map failed"); }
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
            bool headset = VrCameraRig.HeadsetActive;
            if (output == null || !output.IsAlive || !FocusRule.HoldsOnPlayer(CameraManager.ActiveMode, SpectatorCamera.IsFirstPerson, headset, CasterConfig.VrMode.Value)) return FindsOwnFocus;
            Transform? subject = ReplaySession.Player is { } replay ? replay.Spectated?.Body : Subject()?.transform;
            if (subject == null) return FindsOwnFocus;
            return Mathf.Max(NearestFocus, Vector3.Distance(output.Transform.position, subject.position));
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
            if (!headset && !IsWindow(camera)) return;
            if (headset ? !Settings.InHeadset.Value : !Settings.OnScreen.Value) return;
            ZfxView? view = ViewFor(camera);
            if (view == null) return;
            ZfxEnvironment surroundings = environment;
            if (surroundings.SkyDistance <= 0f) surroundings.SkyDistance = camera.farClipPlane * EndlessSkyShare;
            ZfxQuality quality = governor.Limit(WantedQuality(headset));
            if (!headset && Settings.SteadyPicture.Value) Shake(camera, view);
            else view.HoldStill();
            view.Configure(look, quality, Settings.SmoothEdges.Value, Settings.RealSurfaces.Value, headset, surroundings, grade!.Texture);
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(view);
        }

        private void Shake(Camera camera, ZfxView view)
        {
            camera.ResetProjectionMatrix();
            camera.projectionMatrix = view.Jitter(camera.projectionMatrix, camera.pixelWidth, camera.pixelHeight);
            shaken = camera;
        }

        private void OnEndCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (!ReferenceEquals(camera, shaken)) return;
            shaken = null;
            camera.ResetProjectionMatrix();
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
            view = new ZfxView(shader, ShaderLibrary.Find(ShaderLibrary.Surface));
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
            RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            ZoneManagement.OnZoneChange -= OnZoneChange;
            foreach (ZfxView view in views.Values) view.Dispose();
            views.Clear();
            cover?.Dispose();
            cover = null;
            skyCover?.Dispose();
            skyCover = null;
            gameSky.Dispose();
            grade?.Dispose();
            grade = null;
            ReducedTo = null;
            base.OnDestroy();
        }
    }
}
