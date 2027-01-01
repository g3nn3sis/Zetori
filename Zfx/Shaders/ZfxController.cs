// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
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
using Zetori.GameCamera.Cinema;
using Zetori.GameCamera.Modes;
using Zetori.GameCamera.Vr;
using Zetori.Player;
using Zetori.Replay;
using Zetori.Shared;
using Zetori.Shared.Assets;
using Zetori.Sky;
using Zetori.Sky.Rendering;
using Zetori.UI.Loading;
using Zetori.World;
using Zetori.Zfx.Shaders.Cover;
using Zetori.Zfx.Shaders.Grading;
using Zetori.Zfx.Shaders.Lamps;
using Zetori.Zfx.Shaders.Looks;
using Zetori.Zfx.Shaders.MapLighting;
using Zetori.Zfx.Shaders.Rendering;
using Zetori.Zfx.Shaders.Surfaces.Materials;

namespace Zetori.Zfx.Shaders
{
    internal sealed class ZfxController : ObjectComponent
    {
        private const float GameSkyInterval = 4f;
        private const float GameSkyDistance = 240f;
        private const float EndlessSkyShare = 0.6f;
        private const float FindsOwnFocus = 0f;
        private const float NearestFocus = 0.4f;
        private const float RainRate = 0.35f;
        private const float SoakRate = 1f / 22f;
        private const float DryRate = 1f / 55f;
        private const float MistFloor = 2f;
        private const float DesktopTarget = 1f / 60f;
        private const float CloudSpeed = 1.6f;
        private const float CloudCycle = 4096f;
        private const string CatalogueResource = "Zetori.Zfx.surfaces.txt";
        private const int SkyCoverResolution = 1024;
        private const int FarCoverResolution = 2048;
        private const float NearMove = 6f;
        private const float NearAge = 5f;
        private const float FarMove = 30f;
        private const float FarAge = 20f;
        private const float LowestHeadsetRate = 60f;
        private const float HeadsetCoverSlack = 2f;
        private const float HighestAboveGround = 12f;
        private const float GroundSearch = 120f;
        private const int ComparedFrames = 3;

        private readonly Dictionary<Camera, ZfxView> views = new Dictionary<Camera, ZfxView>();
        private readonly ZfxLook chosen = new ZfxLook();
        private readonly ZfxLook look = new ZfxLook();
        private readonly ZfxLook restingLook = new ZfxLook();
        private readonly ZfxGovernor governor = new ZfxGovernor();
        private readonly SkyMapBaker gameSky = new SkyMapBaker();
        private readonly CoverLayer nearSun = new CoverLayer("Zetori ZFX Cover", CoverSpan.Near, NearMove, NearAge);
        private readonly CoverLayer nearSky = new CoverLayer("Zetori ZFX Sky Cover", CoverSpan.Near, NearMove, NearAge);
        private readonly CoverLayer farSun = new CoverLayer("Zetori ZFX Far Cover", CoverSpan.FarSun, FarMove, FarAge);
        private readonly CoverLayer farSky = new CoverLayer("Zetori ZFX Far Sky Cover", CoverSpan.FarSky, FarMove, FarAge);
        private readonly CoverSubjects coverSubjects = new CoverSubjects();
        private readonly ZfxPlayers players = new ZfxPlayers();
        private readonly LampFinder lamps = new LampFinder();
        private readonly MapLight mapLight = new MapLight();
        private GradeTexture? grade;
        private AtlasReader? atlases;
        private WholeMapLight? wholeMap;
        private ZfxEnvironment environment;
        private Texture? gameSkyMap;
        private Camera? gameWindow;
        private Camera? shaken;
        private float nextGameSky;
        private float changingLight = 1f;
        private float rain;
        private float soaked;
        private Vector2 cloudOffset;
        private bool lookChanged = true;
        private bool headsetInUse;

        internal static ZfxQuality? WindowReducedTo { get; private set; }

        internal static ZfxQuality? HeadsetReducedTo { get; private set; }

        internal static bool WindowRests { get; private set; }

        internal static bool HeadsetRests { get; private set; }

        internal static LampBoard? LitLamps { get; private set; }

        internal static bool LampsLit => LitLamps != null;

        internal static SunShade Shade { get; private set; }

        internal static bool Relit { get; private set; }

        private static ZfxSettings Settings => CasterConfig.Zfx;

        private static bool cutPending;

        private static int comparedAt = -ComparedFrames;

        internal static void Cut() => cutPending = true;

        internal static void Compare() => comparedAt = Time.frameCount;

        private static bool Comparing => Time.frameCount - comparedAt < ComparedFrames;

        private static bool TakeCut()
        {
            if (!cutPending) return false;
            cutPending = false;
            return true;
        }

        protected override void Awake()
        {
            base.Awake();
            grade = new GradeTexture();
            atlases = CreateAtlasReader();
            wholeMap = CreateWholeMapLight();
            foreach (ConfigEntry<float> control in Settings.Controls) WatchSetting(control, OnLookChanged);
            WatchSetting(Settings.Strength, OnLookChanged);
            WatchSetting(Settings.ScreenQuality, governor.Reset);
            WatchSetting(Settings.HeadsetQuality, governor.Reset);
            WatchSetting(Settings.OnScreen, governor.Reset);
            WatchSetting(Settings.InHeadset, governor.Reset);
            WatchSetting(Settings.Enabled, ForgetHistory);
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            ZoneManagement.OnZoneChange += OnZoneChange;
        }

        private static AtlasReader? CreateAtlasReader()
        {
            Shader? print = ShaderLibrary.Find(ShaderLibrary.Print);
            byte[]? catalogue = EmbeddedResources.Read(CatalogueResource);
            return print != null && catalogue != null ? new AtlasReader(print, SurfaceCatalogue.Parse(Encoding.ASCII.GetString(catalogue))) : null;
        }

        private static WholeMapLight? CreateWholeMapLight()
        {
            Shader? blocks = ShaderLibrary.Find(ShaderLibrary.Blocks);
            ComputeShader? light = ShaderLibrary.Compute(ShaderLibrary.MapLight);
            if (blocks == null || light == null || !SystemInfo.supportsComputeShaders || !SystemInfo.supports3DRenderTextures || !light.HasKernel("Gather") || !light.IsSupported(light.FindKernel("Gather")))
            {
                Log.WarningOnce("zfx-map-light", "This graphics card cannot run Map Light, so ZFX leaves it out.");
                return null;
            }
            return new WholeMapLight(blocks, light);
        }

        private void ForgetCover()
        {
            nearSun.Forget();
            nearSky.Forget();
            farSun.Forget();
            farSky.Forget();
            lamps.Forget();
        }

        private void ForgetMap()
        {
            ForgetCover();
            atlases?.Refresh();
            wholeMap?.Refresh();
        }

        private void OnLookChanged() => lookChanged = true;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ForgetMap();

        private void OnSceneUnloaded(Scene scene)
        {
            ForgetMap();
            wholeMap?.Forget();
        }

        private void OnZoneChange(ZoneData[] zones) => ForgetMap();

        private void ForgetHistory()
        {
            foreach (ZfxView view in views.Values) view.Forget();
            governor.Reset();
            ForgetCover();
        }

        private void LateUpdate()
        {
            LitLamps = null;
            Shade = default;
            Relit = false;
            if (!Settings.Enabled.Value) return;
            try { Prepare(PictureClock.Step); }
            catch (Exception e) { Log.ExceptionOnce("zfx-prepare", e, "Preparing ZFX failed"); }
        }

        private void Prepare(float deltaTime)
        {
            if (lookChanged)
            {
                lookChanged = false;
                Settings.Read(chosen);
                BlendLook();
                grade!.Invalidate();
            }
            FollowMapLight(deltaTime);
            grade!.Tick(look);
            Govern(deltaTime);
            environment = Surroundings(deltaTime);
            CoverWorld();
            BounceLight();
            LightLamps();
            ReadMaterials();
            Prune();
        }

        private void FollowMapLight(float deltaTime)
        {
            if (TryCoverCentre(out Vector3 viewer, out _, out _)) mapLight.Follow(viewer, environment.Night > 0.5f, deltaTime);
            float changing = chosen.Uses(ZfxControl.OwnLight) ? mapLight.Changing : 1f;
            if (changing == changingLight) return;
            changingLight = changing;
            BlendLook();
        }

        private void BlendLook()
        {
            look.Blend(ZfxLook.Plain, chosen, Settings.Strength.Value);
            look.KeepPaintedLight(changingLight);
            restingLook.RestFrom(look);
        }

        private void Govern(float deltaTime)
        {
            bool headset = VrCameraRig.HeadsetActive;
            if (headset != headsetInUse || !Settings.KeepFrameRate.Value) governor.Reset();
            headsetInUse = headset;
            ZfxQuality? window = Settings.OnScreen.Value ? Settings.ScreenQuality.Value : null;
            ZfxQuality? eyes = headset && Settings.InHeadset.Value ? Settings.HeadsetQuality.Value : null;
            if (Settings.KeepFrameRate.Value && !LoadingScreen.Showing) governor.Observe(deltaTime, TargetFrame(), window, eyes, headset);
            WindowReducedTo = window is { } screen && WindowQuality != screen ? WindowQuality : null;
            HeadsetReducedTo = eyes is { } worn && HeadsetQuality != worn ? HeadsetQuality : null;
            WindowRests = window != null && governor.WindowRests;
            HeadsetRests = eyes != null && governor.HeadsetRests;
        }

        private static float TargetFrame() =>
            VrCameraRig.HeadsetActive ? 1f / Mathf.Max(LowestHeadsetRate, XRDevice.refreshRate) : DesktopTarget;

        private ZfxQuality WindowQuality => governor.LimitWindow(Settings.ScreenQuality.Value);

        private ZfxQuality HeadsetQuality => governor.LimitHeadset(Settings.HeadsetQuality.Value);

        private bool EasesWindow => headsetInUse && Settings.KeepFrameRate.Value && !PictureClock.Paced;

        private bool Relights(ZfxQuality quality, bool eased) =>
            Settings.RealSurfaces.Value && look.Uses(ZfxControl.OwnLight) && ZfxBudget.Relights(quality, eased);

        private bool WindowRelights => Settings.OnScreen.Value && Relights(WindowQuality, EasesWindow);

        private bool HeadsetRelights => headsetInUse && Settings.InHeadset.Value && Relights(HeadsetQuality, true);

        private bool ReadsSurfaces(ZfxQuality quality, bool eased) =>
            Settings.RealSurfaces.Value && ZfxBudget.ReadsSurfaces(eased, Relights(quality, eased));

        private ZfxEnvironment Surroundings(float deltaTime)
        {
            SkyLighting sky = SkyController.Lighting ?? GameSky();
            bool raining = TimeManager.TryReadEnvironment(out _, out bool wet) && wet && Settings.RainReacts.Value;
            rain = Mathf.MoveTowards(rain, raining ? 1f : 0f, RainRate * deltaTime);
            soaked = Mathf.MoveTowards(soaked, raining ? 1f : 0f, (raining ? SoakRate : DryRate) * deltaTime);
            float blown = CloudSpeed * CasterConfig.Sky.CloudDrift.Value * deltaTime;
            cloudOffset = new Vector2(Mathf.Repeat(cloudOffset.x + blown, CloudCycle), Mathf.Repeat(cloudOffset.y + blown * 0.4f, CloudCycle));
            players.Find();
            if (MarksPlayers) players.MarkNext();
            return new ZfxEnvironment
            {
                SkyMap = sky.Map,
                SkyRotation = sky.Rotation,
                SkyBrightness = sky.Brightness,
                SkyDistance = sky.Endless ? 0f : GameSkyDistance,
                SunDirection = sky.SunDirection,
                LightDirection = sky.LightDirection,
                SunColor = sky.SunColor.linear,
                SunVisibility = Mathf.Clamp01(sky.SunLight * (1f - rain * 0.7f)) * changingLight,
                SunBoost = chosen.SunBoost,
                SkyBoost = chosen.SkyBoost,
                FogColor = sky.Haze.linear,
                Rain = rain,
                Soaked = soaked,
                FocusDistance = FocusDistance(),
                Players = players.Places,
                PlayerCount = players.Count,
                PlayerMoves = players.Moves,
                Night = sky.Night,
                PaintedMap = 1f - mapLight.Changing,
                CloudOffset = cloudOffset,
                CloudShare = 1f - rain
            };
        }

        private bool MarksPlayers =>
            (Settings.OnScreen.Value && ReadsSurfaces(WindowQuality, EasesWindow)) || (headsetInUse && Settings.InHeadset.Value && ReadsSurfaces(HeadsetQuality, true));

        private bool AllRest => (WindowRests || !Settings.OnScreen.Value) && HeadsetRests;

        private bool NeedsCover => look.Uses(ZfxControl.LiveRays) || look.Uses(ZfxControl.WorldShadows) || look.Uses(ZfxControl.LeafGlow) || look.Uses(ZfxControl.SunDust) || (look.Uses(ZfxControl.MapLight) && WindowRelights);

        private void CoverWorld()
        {
            if (AllRest) return;
            bool relights = WindowRelights || HeadsetRelights;
            Relit = relights;
            bool shades = NeedsCover && environment.SunVisibility > ZfxView.LeastSunVisibility;
            bool shelters = environment.Soaked > 0f;
            bool looksUp = relights || shelters;
            bool airy = looksUp || look.Uses(ZfxControl.OwnLight);
            if ((!airy && !shades) || !TryCoverCentre(out Vector3 centre, out ZfxQuality quality, out int layers)) return;
            DrawOneCover(centre, layers, ZfxBudget.For(quality).CoverResolution, shades, looksUp, airy);
            if (shades)
            {
                environment.SunCover = nearSun.Texture;
                environment.SunCoverMatrix = nearSun.WorldToMap;
                Shade = new SunShade(nearSun.Texture, nearSun.WorldToMap);
                environment.FarSunCover = farSun.Texture;
                environment.FarSunMatrix = farSun.WorldToMap;
            }
            if (looksUp)
            {
                environment.SkyCover = nearSky.Texture;
                environment.SkyCoverMatrix = nearSky.WorldToMap;
            }
            if (!airy) return;
            environment.FarSkyCover = farSky.Texture;
            environment.FarSkyMatrix = farSky.WorldToMap;
        }

        private void BounceLight()
        {
            if (wholeMap == null || WindowRests || !WindowRelights || !look.Uses(ZfxControl.MapLight) || !ZfxBudget.BouncesAround(WindowQuality, EasesWindow)) return;
            if (!TryWindowCentre(out Vector3 viewer, out int layers)) return;
            try
            {
                if (wholeMap.Redraws(NearGround(viewer), Time.unscaledTime)) wholeMap.Draw(layers, coverSubjects.Gather());
                wholeMap.Light(ref environment, ZfxBudget.For(WindowQuality).MapRays, Mathf.Min(1f, look[ZfxControl.LampLight]));
            }
            catch (Exception e) { Log.ExceptionOnce("zfx-map-light-draw", e, "Lighting the whole map failed"); }
        }

        private void ReadMaterials()
        {
            if (atlases == null || EasesWindow || !Settings.OnScreen.Value || !Settings.RealSurfaces.Value || !look.Uses(ZfxControl.Materials)) return;
            atlases.Tick();
            environment.Kinds = atlases.Table;
            environment.KindMasks = atlases.Masks;
            environment.KindShapes = atlases.Shapes;
            environment.KindCount = atlases.Count;
            environment.MaterialLayers = ShaderLibrary.Layers(ShaderLibrary.Materials);
        }

        private void DrawOneCover(Vector3 centre, int layers, int resolution, bool shades, bool looksUp, bool airy)
        {
            Vector3 toward = environment.LightDirection;
            float slack = headsetInUse ? HeadsetCoverSlack : 1f;
            if (shades && nearSun.Redraw(centre, toward, resolution, layers, coverSubjects, slack)) return;
            if (looksUp && nearSky.Redraw(centre, Vector3.up, SkyCoverResolution, layers, coverSubjects, slack)) return;
            if (shades && farSun.Redraw(centre, toward, FarCoverResolution, layers, coverSubjects, slack)) return;
            if (airy) farSky.Redraw(centre, Vector3.up, FarCoverResolution, layers, coverSubjects, slack);
        }

        private void LightLamps()
        {
            if (AllRest || !look.Uses(ZfxControl.LampLight) || !TryCoverCentre(out Vector3 viewer, out _, out _)) return;
            lamps.Find(viewer, look[ZfxControl.LampLight], look[ZfxControl.LampColor]);
            environment.Lamps = lamps.Board.Places;
            environment.LampColors = lamps.Board.Colors;
            environment.LampCount = lamps.Board.Count;
            LitLamps = lamps.Board;
        }

        private bool TryCoverCentre(out Vector3 centre, out ZfxQuality quality, out int layers)
        {
            centre = default;
            layers = 0;
            quality = HeadsetQuality;
            if (headsetInUse && Settings.InHeadset.Value && !PictureClock.Paced && TryPlayerCentre(out centre, out layers)) return true;
            quality = WindowQuality;
            return Settings.OnScreen.Value && TryWindowCentre(out centre, out layers);
        }

        private static bool TryWindowCentre(out Vector3 centre, out int layers)
        {
            CameraWrapper? output = CameraManager.camera;
            if (output == null || !output.IsAlive) return TryPlayerCentre(out centre, out layers);
            centre = output.Transform.position;
            layers = output.Camera.cullingMask;
            return true;
        }

        private static Vector3 NearGround(Vector3 viewer)
        {
            GTPlayer? player = GTPlayer.Instance;
            int layers = player != null ? player.locomotionEnabledLayers.value : Physics.DefaultRaycastLayers;
            if (Physics.Raycast(viewer, Vector3.down, out RaycastHit ground, GroundSearch, layers, QueryTriggerInteraction.Ignore))
                viewer.y = Mathf.Min(viewer.y, ground.point.y + HighestAboveGround);
            return viewer;
        }

        private static bool TryPlayerCentre(out Vector3 centre, out int layers)
        {
            centre = default;
            layers = 0;
            GTPlayer? player = GTPlayer.Instance;
            if (player == null || player.mainCamera == null) return false;
            centre = player.transform.position;
            layers = player.mainCamera.cullingMask;
            return true;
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

        private static float FogFloor(float viewer)
        {
            GTPlayer? player = GTPlayer.Instance;
            return (player != null ? Mathf.Min(player.transform.position.y, viewer) : viewer) - MistFloor;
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
            bool cinema = !headset && MapCinema.Films(camera);
            if (!headset && !cinema && !IsWindow(camera)) return;
            if (headset ? !Settings.InHeadset.Value : !Settings.OnScreen.Value || Comparing) return;
            ZfxView? view = ViewFor(camera);
            if (view == null) return;
            if (cinema ? MapCinema.TakeCut() : !headset && TakeCut()) view.Forget();
            ZfxEnvironment surroundings = environment;
            if (surroundings.SkyDistance <= 0f) surroundings.SkyDistance = camera.farClipPlane * EndlessSkyShare;
            surroundings.FogBase = FogFloor(camera.transform.position.y);
            if (cinema) surroundings.FocusDistance = FindsOwnFocus;
            ZfxQuality quality = headset ? HeadsetQuality : WindowQuality;
            bool eased = headset || EasesWindow;
            bool rests = headset ? HeadsetRests : WindowRests;
            if (!eased && !cinema && Settings.SteadyPicture.Value) Shake(camera, view);
            else view.HoldStill();
            view.Configure(rests ? restingLook : look, quality, Settings.SmoothEdges.Value, ReadsSurfaces(quality, eased), headset, eased, surroundings, grade!.Texture);
            view.Enqueue(camera.GetUniversalAdditionalCameraData().scriptableRenderer);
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
            nearSun.Dispose();
            nearSky.Dispose();
            farSun.Dispose();
            farSky.Dispose();
            gameSky.Dispose();
            atlases?.Dispose();
            wholeMap?.Dispose();
            grade?.Dispose();
            grade = null;
            WindowReducedTo = null;
            HeadsetReducedTo = null;
            base.OnDestroy();
        }
    }
}
