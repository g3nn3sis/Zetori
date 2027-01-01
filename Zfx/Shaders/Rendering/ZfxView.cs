// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
using Zetori.Shared;
using Zetori.Zfx.Shaders.Cover;
using Zetori.Zfx.Shaders.Looks;
using Zetori.Zfx.Shaders.Surfaces;

namespace Zetori.Zfx.Shaders.Rendering
{
    internal sealed partial class ZfxView : ScriptableRenderPass, IDisposable
    {
        private const string StereoKeyword = "ZFX_STEREO";
        private const int Eyes = 2;
        private const int MaximumBloomLevels = 6;
        private const int MaximumFocusRadius = 18;
        private const float RayThickness = 0.45f;
        private const float OcclusionPower = 1.8f;
        private const float ShadowReach = 3.5f;
        private const float ReflectionReach = 30f;
        private const float LightingRange = 90f;
        private const float MistDensity = 0.055f;
        private const float ShaftReach = 40f;
        private const float ShaftDensity = 0.022f;
        private const float ShaftMistDensity = 0.05f;
        internal const float LeastSunVisibility = 0.01f;
        private const float HeadsetSurfaceScale = 0.75f;
        private const float GlowBounce = 2.5f;
        private const float HazeDensity = 0.012f;
        private const float EyeRate = 1.3f;
        private const float FocusRate = 5f;
        private const float EyeDarkest = -1.1f;
        private const float EyeBrightest = 2f;
        private const float ReferenceHeight = 1080f;
        private const float DaySkyColor = 1.15f;
        private const float NightSkyColor = 0.75f;
        private const float MapCast = 0.6f;
        private const float GuessedBounce = 2.6f;
        private const float FinishedBounce = 1f;
        private const GraphicsFormat PictureFormat = GraphicsFormat.R16G16B16A16_SFloat;
        private const int GlowLevels = 4;
        private const int FrameCycle = 1024;
        private const int GrainCycle = 64;
        private const float GrainStep = 7.13f;

        private static readonly Vector4 DayFloor = new Vector4(0.03f, 0.036f, 0.045f, 0f);
        private static readonly Vector4 NightFloor = new Vector4(0.072f, 0.088f, 0.122f, 1f);
        private static readonly ProfilingSampler[] Samplers = Array.ConvertAll((ZfxStep[])Enum.GetValues(typeof(ZfxStep)), step => new ProfilingSampler($"ZFX {step}"));
        private static readonly string[] Names = Array.ConvertAll((ZfxStep[])Enum.GetValues(typeof(ZfxStep)), step => $"ZFX {step}");

        private readonly Material material;
        private readonly SurfaceRecorder? recorder;
        private readonly OpaquePass opaque = new OpaquePass();
        private readonly ZfxHistory history = new ZfxHistory();
        private readonly ZfxScreenHistory screenHistory = new ZfxScreenHistory();
        private readonly Vector4[] unproject = new Vector4[Eyes];
        private readonly Vector4[] sunUv = new Vector4[Eyes];
        private readonly Matrix4x4[] cameraToWorld = new Matrix4x4[Eyes];
        private readonly Matrix4x4[] worldToCamera = new Matrix4x4[Eyes];
        private readonly Matrix4x4[] viewProjection = new Matrix4x4[Eyes];
        private readonly Matrix4x4[] previousViewProjection = new Matrix4x4[Eyes];
        private readonly TextureHandle[] bloomLevels = new TextureHandle[MaximumBloomLevels];
        private readonly Vector4[] bloomSizes = new Vector4[MaximumBloomLevels];
        private readonly List<(int Id, TextureHandle Texture)> inputs = new List<(int Id, TextureHandle Texture)>(10);
        private ZfxLook look = new ZfxLook();
        private ZfxBudget budget = ZfxBudget.For(ZfxQuality.Balanced);
        private ZfxEnvironment environment;
        private bool headset;
        private bool eased;
        private bool smoothEdges;
        private bool matricesReady;
        private bool steadyReady;
        private Matrix4x4 steadyProjection;
        private Matrix4x4 steadyNow;
        private Matrix4x4 steadyBefore;
        private bool steadies;
        private bool readsSurfaces;
        private int materialDetail;
        private bool bouncesAround;
        private SurfaceTargets surfaces;
        private int slices;
        private int frame;
        private Vector4 fullSize;
        private Vector4 halfSize;

        internal ZfxView(Shader shader, Shader? surfaceShader)
        {
            recorder = surfaceShader != null ? new SurfaceRecorder(surfaceShader) : null;
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        internal void Configure(ZfxLook source, ZfxQuality quality, bool antiAliasing, bool realSurfaces, bool inHeadset, bool isEased, in ZfxEnvironment surroundings, Texture lut)
        {
            look = source;
            budget = ZfxBudget.For(quality);
            bouncesAround = ZfxBudget.BouncesAround(quality, isEased);
            materialDetail = ZfxBudget.MaterialDetail(quality, isEased);
            smoothEdges = antiAliasing;
            readsSurfaces = realSurfaces && recorder != null;
            headset = inHeadset;
            eased = isEased;
            environment = surroundings;
            material.SetTexture(ZfxShaderIds.Lut, lut);
        }

        internal void Forget()
        {
            matricesReady = false;
            steadyReady = false;
            history.Forget();
            screenHistory.Forget();
        }

        internal Matrix4x4 Jitter(Matrix4x4 projection, int width, int height)
        {
            steadies = true;
            steadyProjection = projection;
            return ZfxJitter.Shift(projection, frame, width, height);
        }

        internal void HoldStill() => steadies = false;

        internal void Enqueue(ScriptableRenderer renderer)
        {
            if (Relights) renderer.EnqueuePass(opaque);
            renderer.EnqueuePass(this);
        }

        private bool SeesFinishedLight => Relights && steadies && steadyReady && screenHistory.Valid;

        private bool Surveys => readsSurfaces && Lights;

        private bool Relights => readsSurfaces && look.Uses(ZfxControl.OwnLight) && environment.SkyCover != null;

        private SurfaceDetail Detail => look.Uses(ZfxControl.Materials) ? SurfaceDetail.From(environment, materialDetail, look[ZfxControl.Materials]) : default;

        private bool Lamps => look.Uses(ZfxControl.LampLight) && environment.LampCount > 0;

        private bool Meters => look.Uses(ZfxControl.EyeAdjustment) || Focuses;

        private bool Focuses => !eased && FocusRule.Blurs(look[ZfxControl.FocusBlur], LensRadius);

        private float LensRadius => MaximumFocusRadius * fullSize.y / ReferenceHeight;

        private bool Traces => look.Uses(ZfxControl.Occlusion) || look.Uses(ZfxControl.Bounce) || look.Uses(ZfxControl.SunShadows) || CastsWorldShadows || Lamps || Relights;

        private bool CastsWorldShadows => look.Uses(ZfxControl.WorldShadows) && environment.SunCover != null && environment.SunVisibility > LeastSunVisibility;

        private float Wetness => Mathf.Clamp01(Mathf.Max(look[ZfxControl.Puddles], environment.Soaked * 0.8f));

        private bool Reflects => look.Uses(ZfxControl.Reflections)
            && (look.Uses(ZfxControl.FloorGloss) || look.Uses(ZfxControl.WallGloss) || Wetness > 0.01f);

        private bool Lights => Traces || Reflects || look.Uses(ZfxControl.SkyLight) || look.Uses(ZfxControl.SunLight) || look.Uses(ZfxControl.Fog)
            || look.Uses(ZfxControl.DistanceHaze) || look.Uses(ZfxControl.CloudShadows) || look.Uses(ZfxControl.LeafGlow) || look.Uses(ZfxControl.SurfaceDetail) || look.Uses(ZfxControl.Materials) || look.Uses(ZfxControl.SnowSparkle) || Rooms;

        private bool Rooms => look.Uses(ZfxControl.RoomAir) && (Relights || environment.PaintedMap > 0f);

        private bool LightsAir => Rooms || (Lamps && look.Uses(ZfxControl.Fog));

        private bool Clears => look.Uses(ZfxControl.Clarity) && !headset;

        private bool CastsRays => look.Uses(ZfxControl.SunRays) && environment.SunVisibility > LeastSunVisibility && (sunUv[0].z > 0f || (slices > 1 && sunUv[1].z > 0f));

        private bool CastsShafts => look.Uses(ZfxControl.LiveRays) && environment.SunVisibility > LeastSunVisibility;

        private bool Shades => Lights || CastsRays || CastsShafts || (Fuses && Dusts);

        private int DustCells => headset ? budget.DustCells / 2 : budget.DustCells;

        private bool Dusts => DustCells > 0 && look[ZfxControl.SunDust] * environment.SunVisibility > 0f;

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            var camera = frameData.Get<UniversalCameraData>();
            if (resources.isActiveTargetBackBuffer || !resources.cameraDepthTexture.IsValid()) return;
            Prepare(camera);
            if (steadies || Meters || Relights) screenHistory.Advance((int)fullSize.x, (int)fullSize.y, slices, PictureFormat, steadies);
            SetSurfaces();
            SetMapLight();
            if (Surveys) SurfaceRecorder.UseBothEyes(slices > 1);
            surfaces = Surveys ? recorder!.Record(graph, frameData, resources.cameraDepthTexture, SurfaceSize(fullSize.x), SurfaceSize(fullSize.y), slices, Detail) : default;
            TextureHandle source = resources.activeColorTexture;
            TextureHandle depth = resources.cameraDepthTexture;
            TextureHandle color = source;
            GraphicsFormat format = camera.cameraTargetDescriptor.graphicsFormat;
            bool smooths = smoothEdges && !(headset && camera.cameraTargetDescriptor.msaaSamples > 1);
            if (Fuses)
            {
                HandOn(graph, resources, camera, RecordFused(graph, source, depth, format, smooths));
                return;
            }

            TextureHandle halfDepth = TextureHandle.nullHandle;
            TextureHandle opaquePicture = Relights && frameData.Contains<OpaquePicture>() ? frameData.Get<OpaquePicture>().Color : TextureHandle.nullHandle;
            TextureHandle uncovered = frameData.Contains<VeilPicture>() ? frameData.Get<VeilPicture>().Share : TextureHandle.nullHandle;
            SetRelit(opaquePicture.IsValid());
            if (Shades) color = RecordLighting(graph, color, opaquePicture, uncovered, depth, out halfDepth);
            if (steadies) color = RecordSteady(graph, color, depth);
            TextureHandle meter = Meters ? RecordMeter(graph, color, depth) : TextureHandle.nullHandle;
            if (Focuses) color = RecordFocus(graph, color, depth, meter);
            if (look.Uses(ZfxControl.MotionBlur) && !eased) color = RecordMotion(graph, color, depth);
            TextureHandle rays = CastsRays ? RecordRays(graph, color, halfDepth) : TextureHandle.nullHandle;
            TextureHandle shafts = CastsShafts ? RecordShafts(graph, halfDepth) : TextureHandle.nullHandle;
            TextureHandle clarity = Clears ? RecordClarity(graph, color) : TextureHandle.nullHandle;
            TextureHandle bloom = look.Uses(ZfxControl.Bloom) ? RecordBloom(graph, color, fullSize, Halved(fullSize), budget.BloomLevels) : TextureHandle.nullHandle;
            color = RecordFinish(graph, color, depth, halfDepth, bloom, rays, shafts, meter, clarity, format);
            if (smooths) color = RecordScreen(graph, ZfxStep.Smooth, color, depth, format);
            HandOn(graph, resources, camera, color);
        }

        private void HandOn(RenderGraph graph, UniversalResourceData resources, UniversalCameraData camera, TextureHandle color)
        {
            if (camera.resolveFinalTarget) resources.cameraColor = color;
            else graph.AddBlitPass(color, resources.activeColorTexture, Vector2.one, Vector2.zero, passName: "ZFX Hand On");
            StoreMatrices();
        }

        private void Prepare(UniversalCameraData camera)
        {
            RenderTextureDescriptor descriptor = camera.cameraTargetDescriptor;
            slices = Mathf.Max(1, descriptor.volumeDepth);
            if (slices > 1) material.EnableKeyword(StereoKeyword);
            else material.DisableKeyword(StereoKeyword);
            fullSize = SizeOf(descriptor.width, descriptor.height);
            float scale = budget.ScaleFor(descriptor.width, descriptor.height, headset);
            int halfWidth = Mathf.Max(1, Mathf.RoundToInt(descriptor.width * scale));
            int halfHeight = Mathf.Max(1, Mathf.RoundToInt(descriptor.height * scale));
            halfSize = SizeOf(halfWidth, halfHeight);
            int views = camera.xr.enabled ? Mathf.Min(Eyes, camera.xr.viewCount) : 1;
            for (int eye = 0; eye < Eyes; eye++) PrepareEye(camera, eye, Mathf.Min(eye, views - 1));
            if (Shades) history.Advance(halfWidth, halfHeight, slices);
            else history.Forget();
            frame = (frame + 1) % FrameCycle;
            if (steadies) steadyNow = steadyProjection * camera.GetViewMatrix();
            if (!steadyReady) steadyBefore = steadyNow;
            SetMaterial(descriptor);
        }

        private void PrepareEye(UniversalCameraData camera, int eye, int view)
        {
            Matrix4x4 worldToView = camera.GetViewMatrix(view);
            Matrix4x4 projection = camera.GetProjectionMatrix(view);
            worldToCamera[eye] = worldToView;
            cameraToWorld[eye] = worldToView.inverse;
            unproject[eye] = new Vector4(1f / projection.m00, 1f / projection.m11, projection.m02 / projection.m00, projection.m12 / projection.m11);
            viewProjection[eye] = projection * worldToView;
            if (!matricesReady) previousViewProjection[eye] = viewProjection[eye];
            sunUv[eye] = SunOnScreen(viewProjection[eye], cameraToWorld[eye]);
        }

        private Vector4 SunOnScreen(Matrix4x4 projected, Matrix4x4 toWorld)
        {
            Vector3 position = toWorld.GetColumn(3);
            Vector3 far = position + environment.SunDirection * 1000f;
            Vector4 clip = projected * new Vector4(far.x, far.y, far.z, 1f);
            if (clip.w <= 0f) return Vector4.zero;
            var uv = new Vector2(clip.x / clip.w * 0.5f + 0.5f, clip.y / clip.w * 0.5f + 0.5f);
            float outside = Mathf.Max(Mathf.Abs(uv.x - 0.5f), Mathf.Abs(uv.y - 0.5f)) - 0.5f;
            return new Vector4(uv.x, uv.y, Mathf.Clamp01(1f - outside * 1.6f) * environment.SunVisibility, 0f);
        }

        private void StoreMatrices()
        {
            for (int eye = 0; eye < Eyes; eye++) previousViewProjection[eye] = viewProjection[eye];
            matricesReady = true;
            steadyBefore = steadyNow;
            steadyReady = steadies;
        }

        private void SetMaterial(RenderTextureDescriptor descriptor)
        {
            float lensScale = descriptor.height / ReferenceHeight;
            bool steady = matricesReady && history.Valid;
            float wetness = Wetness;
            float mist = look[ZfxControl.Fog] + environment.Rain * 0.08f;
            material.SetVectorArray(ZfxShaderIds.Unproject, unproject);
            material.SetVectorArray(ZfxShaderIds.SunUv, sunUv);
            material.SetMatrixArray(ZfxShaderIds.CameraToWorld, cameraToWorld);
            material.SetMatrixArray(ZfxShaderIds.WorldToCamera, worldToCamera);
            material.SetMatrixArray(ZfxShaderIds.PreviousViewProjection, previousViewProjection);
            material.SetTexture(ZfxShaderIds.SkyMap, environment.SkyMap != null ? environment.SkyMap : Texture2D.grayTexture);
            material.SetVector(ZfxShaderIds.HalfSize, halfSize);
            material.SetVector(ZfxShaderIds.Room, new Vector4(Rooms ? look[ZfxControl.RoomAir] : 0f, environment.PaintedMap, LightsAir ? 1f : 0f, Clears ? look[ZfxControl.Clarity] : 0f));
            SetShafts();
            SetNature();
            material.SetVector(ZfxShaderIds.Frame, new Vector4(frame, Time.time, steady ? 1f : 0f, frame % GrainCycle * GrainStep));
            material.SetVector(ZfxShaderIds.Sky, new Vector4(environment.SkyDistance, environment.SkyBrightness, environment.SkyRotation, MapCast * OwnLightStrength.SunHeight(environment) * (1f - environment.Night)));
            material.SetVector(ZfxShaderIds.Trace, new Vector4(look[ZfxControl.Radius], budget.RaySteps, budget.Rays, RayThickness));
            material.SetVector(ZfxShaderIds.Lighting, new Vector4(look[ZfxControl.Occlusion], look[ZfxControl.Bounce], OcclusionPower, LightingRange));
            Vector3 sun = environment.LightDirection;
            material.SetVector(ZfxShaderIds.SunDirection, new Vector4(sun.x, sun.y, sun.z, environment.SunVisibility));
            Color sunColor = environment.SunColor;
            material.SetVector(ZfxShaderIds.SunColor, new Vector4(sunColor.r, sunColor.g, sunColor.b, look.PaintedSunLight * environment.SunVisibility));
            material.SetVector(ZfxShaderIds.Relight, new Vector4(look.PaintedSkyLight, look.PaintedSkyLight * 0.5f, ShadowReach, budget.ShadowSteps));
            material.SetVector(ZfxShaderIds.Reflect, new Vector4(look[ZfxControl.Reflections], look[ZfxControl.Roughness], ReflectionReach, budget.ReflectionSteps));
            material.SetVector(ZfxShaderIds.Surface, new Vector4(look[ZfxControl.FloorGloss], wetness, 0.55f, look[ZfxControl.WallGloss]));
            material.SetVector(ZfxShaderIds.Fog, new Vector4(mist * mist * MistDensity, 1f / look[ZfxControl.FogHeight], environment.FogBase, 0.96f));
            Color fog = environment.FogColor;
            material.SetVector(ZfxShaderIds.FogColor, new Vector4(fog.r, fog.g, fog.b, look[ZfxControl.FogSkyColor]));
            material.SetVector(ZfxShaderIds.BloomSettings, new Vector4(look[ZfxControl.BloomThreshold], look[ZfxControl.BloomThreshold] * 0.5f + 0.05f, look[ZfxControl.Bloom], look[ZfxControl.BloomSpread]));
            material.SetVector(ZfxShaderIds.BloomTint, Vector4.one);
            material.SetVector(ZfxShaderIds.RaySettings, new Vector4(CastsRays ? look[ZfxControl.SunRays] : 0f, 0.85f, 0.965f, budget.SunRaySamples));
            material.SetVector(ZfxShaderIds.Lens, new Vector4(headset ? 0f : look[ZfxControl.ColorFringe], headset ? 0f : look[ZfxControl.Vignette], 0.55f, look[ZfxControl.Grain]));
            material.SetVector(ZfxShaderIds.Focus, new Vector4(environment.FocusDistance, look[ZfxControl.FocusBlur], LensRadius, look[ZfxControl.MotionBlur]));
            material.SetVector(ZfxShaderIds.Finish, new Vector4(look[ZfxControl.Sharpen], 0f, 1f, Grading.GradeLut.Size));
            material.SetVector(ZfxShaderIds.Style, new Vector4(look[ZfxControl.Outline], Mathf.Max(1f, lensScale * 1.4f), look[ZfxControl.Posterize], 0f));
            material.SetVector(ZfxShaderIds.StyleColor, new Vector4(0.012f, 0.012f, 0.02f, 1f));
        }

        private void SetNature()
        {
            float adapted = 1f - Mathf.Exp(-EyeRate * PictureClock.Step);
            material.SetVector(ZfxShaderIds.WorldShadow, new Vector4(CastsWorldShadows ? look[ZfxControl.WorldShadows] : 0f, budget.ShadowTaps, 0.5f / CoverSpan.Near.HalfSize, CoverSpan.Near.DepthRange));
            material.SetVector(ZfxShaderIds.CloudShade, new Vector4(look[ZfxControl.CloudShadows] * environment.CloudShare, environment.CloudOffset.x, environment.CloudOffset.y, look[ZfxControl.SunShadows]));
            material.SetVector(ZfxShaderIds.Air, new Vector4(look[ZfxControl.DistanceHaze] * HazeDensity, Dusts ? look[ZfxControl.SunDust] * environment.SunVisibility : 0f, DustCells, 0f));
            material.SetVector(ZfxShaderIds.Eye, new Vector4(look[ZfxControl.EyeAdjustment], adapted, EyeDarkest, EyeBrightest));
            material.SetVector(ZfxShaderIds.FocusPull, new Vector4(1f - Mathf.Exp(-FocusRate * PictureClock.Step), FocusRule.WidestBlur(look[ZfxControl.FocusBlur], LensRadius), 0f, 0f));
            material.SetMatrix(ZfxShaderIds.SteadyNow, steadyNow);
            material.SetMatrix(ZfxShaderIds.SteadyBefore, steadyBefore);
            if (environment.Players != null) material.SetVectorArray(ZfxShaderIds.Players, environment.Players);
            material.SetFloat(ZfxShaderIds.PlayerCount, environment.PlayerCount);
        }

        private void SetShafts()
        {
            Vector4 size = Halved(halfSize);
            float strength = CastsShafts ? look[ZfxControl.LiveRays] * environment.SunVisibility : 0f;
            float density = ShaftDensity + look[ZfxControl.Fog] * ShaftMistDensity;
            bool covered = environment.SunCover != null;
            material.SetTexture(ZfxShaderIds.SunCover, covered ? environment.SunCover : Texture2D.blackTexture);
            material.SetMatrix(ZfxShaderIds.SunMap, environment.SunCoverMatrix);
            material.SetVector(ZfxShaderIds.Shaft, new Vector4(strength, ShaftReach, density, covered ? 1f : 0f));
            material.SetVector(ZfxShaderIds.ShaftSteps, new Vector4(budget.ShaftSteps, size.x, size.y, 0f));
        }

        private int SurfaceSize(float size) => Mathf.Max(1, Mathf.RoundToInt(size * (headset ? HeadsetSurfaceScale : 1f)));

        private void SetSurfaces()
        {
            float night = environment.Night;
            float remembered = screenHistory.Valid ? 1f : 0f;
            material.SetVector(ZfxShaderIds.Matter, new Vector4(look[ZfxControl.LeafGlow], look[ZfxControl.SurfaceDetail], remembered > 0f && (steadyReady || !steadies) ? 1f : 0f, remembered));
            material.SetVector(ZfxShaderIds.Own, new Vector4(Relights ? look[ZfxControl.OwnLight] : 0f, OwnLightStrength.Sun(environment), OwnLightStrength.Sky(environment), Surveys ? 1f : 0f));
            material.SetVector(ZfxShaderIds.OwnFloor, Vector4.Lerp(DayFloor, NightFloor, night));
            material.SetVector(ZfxShaderIds.LampSettings, new Vector4(Lamps ? environment.LampCount : 0f, look[ZfxControl.LampLight] * GlowBounce, 0f, look[ZfxControl.LampColor]));
            material.SetTexture(ZfxShaderIds.SkyCover, environment.SkyCover != null ? environment.SkyCover : Texture2D.blackTexture);
            material.SetMatrix(ZfxShaderIds.SkyCoverMap, environment.SkyCoverMatrix);
            material.SetTexture(ZfxShaderIds.FarSunCover, environment.FarSunCover != null ? environment.FarSunCover : Texture2D.blackTexture);
            material.SetTexture(ZfxShaderIds.FarSkyCover, environment.FarSkyCover != null ? environment.FarSkyCover : Texture2D.blackTexture);
            material.SetMatrix(ZfxShaderIds.FarSunMap, environment.FarSunMatrix);
            material.SetMatrix(ZfxShaderIds.FarSkyMap, environment.FarSkyMatrix);
            material.SetVector(ZfxShaderIds.FarCover, new Vector4(0.5f / CoverSpan.FarSun.HalfSize, CoverSpan.FarSun.DepthRange, environment.FarSunCover != null ? 1f : 0f, environment.FarSkyCover != null && look.Uses(ZfxControl.OwnLight) ? 1f : 0f));
            material.SetVector(ZfxShaderIds.Rain, new Vector4(environment.Rain, environment.Soaked, environment.SkyCover != null ? 1f : 0f, look[ZfxControl.SnowSparkle]));
            if (environment.PlayerMoves != null) material.SetVectorArray(ZfxShaderIds.PlayerMoves, environment.PlayerMoves);
            if (environment.Lamps == null || environment.LampColors == null) return;
            material.SetVectorArray(ZfxShaderIds.Lamps, environment.Lamps);
            material.SetVectorArray(ZfxShaderIds.LampColors, environment.LampColors);
        }

        private void SetMapLight()
        {
            bool shines = bouncesAround && Relights && environment.MapProbes != null && environment.MapBlocks != null;
            material.SetVector(ZfxShaderIds.MapLight, new Vector4(shines ? look.MapLight : 0f, 0f, 0f, 0f));
            if (!shines) return;
            material.SetVector(ZfxShaderIds.GridStart, environment.MapStart);
            material.SetTexture(ZfxShaderIds.MapBlocks, environment.MapBlocks);
            material.SetTexture(ZfxShaderIds.MapProbes, environment.MapProbes);
        }

        private void SetRelit(bool splitsPicture) =>
            material.SetVector(ZfxShaderIds.Relit, new Vector4(splitsPicture ? 1f : 0f, SeesFinishedLight ? 1f : 0f, SeesFinishedLight ? FinishedBounce : GuessedBounce, Mathf.Lerp(DaySkyColor, NightSkyColor, environment.Night) * (1f + environment.SkyBoost)));

        private void ReadSurfaces()
        {
            Read(ZfxShaderIds.Albedo, surfaces.Albedo);
            Read(ZfxShaderIds.SurfaceNormal, surfaces.Normal);
            Read(ZfxShaderIds.Emission, surfaces.Emission);
            Read(ZfxShaderIds.SurfaceDepth, surfaces.Depth);
            Read(ZfxShaderIds.Relief, surfaces.Relief);
        }

        private TextureHandle RecordBaked(RenderGraph graph, TextureHandle color, TextureHandle depth)
        {
            TextureHandle baked = graph.ImportTexture(screenHistory.Baked);
            Read(ZfxShaderIds.Source, color);
            Read(ZfxShaderIds.Depth, depth);
            Read(ZfxShaderIds.Baked, graph.ImportTexture(screenHistory.PreviousBaked));
            ReadSurfaces();
            Draw(graph, ZfxStep.Baked, baked, TextureHandle.nullHandle, fullSize, SizeOf(1, 1));
            return baked;
        }

        private TextureHandle RecordSteady(RenderGraph graph, TextureHandle color, TextureHandle depth)
        {
            TextureHandle steady = graph.ImportTexture(screenHistory.Picture);
            Read(ZfxShaderIds.Source, color);
            Read(ZfxShaderIds.Depth, depth);
            Read(ZfxShaderIds.History, graph.ImportTexture(screenHistory.PreviousPicture));
            ReadSurfaces();
            Draw(graph, ZfxStep.Steady, steady, TextureHandle.nullHandle, fullSize, fullSize);
            return steady;
        }

        private TextureHandle RecordMeter(RenderGraph graph, TextureHandle color, TextureHandle depth)
        {
            TextureHandle meter = graph.ImportTexture(screenHistory.Meter);
            Read(ZfxShaderIds.Source, color);
            Read(ZfxShaderIds.Depth, depth);
            Read(ZfxShaderIds.Meter, graph.ImportTexture(screenHistory.PreviousMeter));
            Draw(graph, ZfxStep.Meter, meter, TextureHandle.nullHandle, fullSize, SizeOf(1, 1));
            return meter;
        }

        private TextureHandle RecordFocus(RenderGraph graph, TextureHandle color, TextureHandle depth, TextureHandle meter)
        {
            TextureHandle soft = Create(graph, fullSize, GraphicsFormat.B10G11R11_UFloatPack32, "_Zfx Soft");
            Read(ZfxShaderIds.Source, color);
            Draw(graph, ZfxStep.Copy, soft, TextureHandle.nullHandle, fullSize, fullSize);

            TextureHandle target = Create(graph, fullSize, PictureFormat, "_Zfx Focused");
            Read(ZfxShaderIds.Source, color);
            Read(ZfxShaderIds.Soft, soft);
            Read(ZfxShaderIds.Depth, depth);
            Read(ZfxShaderIds.Meter, meter);
            Draw(graph, ZfxStep.Focus, target, TextureHandle.nullHandle, fullSize, fullSize);
            return target;
        }

        private TextureHandle RecordShafts(RenderGraph graph, TextureHandle halfDepth)
        {
            Vector4 size = Halved(halfSize);
            TextureHandle traced = Create(graph, size, GraphicsFormat.R16_SFloat, "_Zfx Traced Shafts");
            Read(ZfxShaderIds.HalfDepth, halfDepth);
            Draw(graph, ZfxStep.Shafts, traced, TextureHandle.nullHandle, fullSize, size);

            TextureHandle resolved = graph.ImportTexture(history.Written.Shafts!);
            Read(ZfxShaderIds.HalfDepth, halfDepth);
            Read(ZfxShaderIds.Shafts, traced);
            Read(ZfxShaderIds.History, graph.ImportTexture(history.Previous.Shafts!));
            Read(ZfxShaderIds.HistoryDepth, graph.ImportTexture(history.Previous.Depth!));
            Draw(graph, ZfxStep.ShaftsResolve, resolved, TextureHandle.nullHandle, fullSize, size);
            return resolved;
        }

        private TextureHandle RecordGeometry(RenderGraph graph, TextureHandle depth, out TextureHandle normal)
        {
            TextureHandle halfDepth = graph.ImportTexture(history.Written.Depth!);
            normal = Create(graph, halfSize, GraphicsFormat.A2B10G10R10_UNormPack32, "_Zfx Normal");
            Read(ZfxShaderIds.Depth, depth);
            ReadSurfaces();
            Draw(graph, ZfxStep.Geometry, halfDepth, normal, fullSize, halfSize);
            return halfDepth;
        }

        private TextureHandle RecordShrink(RenderGraph graph, TextureHandle color, GraphicsFormat format)
        {
            TextureHandle dim = Create(graph, halfSize, format, "_Zfx Small Color");
            Read(ZfxShaderIds.Source, color);
            Draw(graph, ZfxStep.Shrink, dim, TextureHandle.nullHandle, fullSize, halfSize);
            return dim;
        }

        private void RecordRayTracing(RenderGraph graph, TextureHandle dim, TextureHandle halfDepth, TextureHandle normal,
            out TextureHandle light, out TextureHandle shadow, out TextureHandle reflection)
        {
            light = TextureHandle.nullHandle;
            shadow = TextureHandle.nullHandle;
            reflection = TextureHandle.nullHandle;
            TextureHandle previousDepth = graph.ImportTexture(history.Previous.Depth!);
            if (Traces) RecordTrace(graph, dim, halfDepth, normal, previousDepth, history.Written, history.Previous, out light, out shadow);
            if (Reflects) reflection = RecordReflections(graph, dim, halfDepth, normal, shadow, previousDepth, history.Written, history.Previous);
        }

        private TextureHandle RecordLighting(RenderGraph graph, TextureHandle color, TextureHandle opaquePicture, TextureHandle uncovered, TextureHandle depth, out TextureHandle halfDepth)
        {
            halfDepth = RecordGeometry(graph, depth, out TextureHandle normal);
            if (!Lights) return color;

            TextureHandle dim = Traces || Reflects || Rooms ? RecordShrink(graph, SeesFinishedLight ? graph.ImportTexture(screenHistory.PreviousPicture) : color, PictureFormat) : color;
            RecordRayTracing(graph, dim, halfDepth, normal, out TextureHandle light, out TextureHandle shadow, out TextureHandle reflection);
            TextureHandle baked = Relights ? RecordBaked(graph, opaquePicture.IsValid() ? opaquePicture : color, depth) : TextureHandle.nullHandle;
            TextureHandle airLight = LightsAir ? RecordAirLight(graph, dim, halfDepth, shadow) : TextureHandle.nullHandle;
            TextureHandle lit = Create(graph, fullSize, PictureFormat, "_Zfx Lit");
            Read(ZfxShaderIds.Source, color);
            Read(ZfxShaderIds.Opaque, opaquePicture);
            Read(ZfxShaderIds.Uncovered, uncovered);
            Read(ZfxShaderIds.Depth, depth);
            Read(ZfxShaderIds.HalfDepth, halfDepth);
            Read(ZfxShaderIds.HalfNormal, normal);
            Read(ZfxShaderIds.Light, light);
            Read(ZfxShaderIds.Shadow, shadow);
            Read(ZfxShaderIds.Reflection, reflection);
            Read(ZfxShaderIds.Baked, baked);
            Read(ZfxShaderIds.AirLight, airLight);
            ReadSurfaces();
            Draw(graph, ZfxStep.Light, lit, TextureHandle.nullHandle, fullSize, fullSize);
            return lit;
        }

        private TextureHandle RecordGlowAround(RenderGraph graph, TextureHandle dim)
        {
            Vector4 size = halfSize;
            for (int level = 0; level < GlowLevels; level++)
            {
                Vector4 smaller = Halved(size);
                TextureHandle next = Create(graph, smaller, GraphicsFormat.B10G11R11_UFloatPack32, "_Zfx Glow Around");
                Read(ZfxShaderIds.Source, dim);
                Draw(graph, ZfxStep.BloomDown, next, TextureHandle.nullHandle, fullSize, size);
                dim = next;
                size = smaller;
            }
            return dim;
        }

        private TextureHandle RecordClarity(RenderGraph graph, TextureHandle color)
        {
            Vector4 size = Halved(Halved(fullSize));
            TextureHandle read = Create(graph, size, GraphicsFormat.R16G16_SFloat, "_Zfx Clarity Read");
            Read(ZfxShaderIds.Source, color);
            Draw(graph, ZfxStep.ClarityRead, read, TextureHandle.nullHandle, fullSize, size);
            TextureHandle fit = Create(graph, size, GraphicsFormat.R16G16_SFloat, "_Zfx Clarity Fit");
            Read(ZfxShaderIds.Source, read);
            Draw(graph, ZfxStep.ClarityFit, fit, TextureHandle.nullHandle, fullSize, size);
            return fit;
        }

        private TextureHandle RecordAirLight(RenderGraph graph, TextureHandle dim, TextureHandle halfDepth, TextureHandle shadow)
        {
            Vector4 size = Halved(halfSize);
            TextureHandle glow = Rooms ? RecordGlowAround(graph, dim) : TextureHandle.nullHandle;
            TextureHandle lit = Create(graph, size, GraphicsFormat.R16G16B16A16_SFloat, "_Zfx Air Light");
            Read(ZfxShaderIds.GlowAround, glow);
            Read(ZfxShaderIds.Shadow, shadow);
            Read(ZfxShaderIds.HalfDepth, halfDepth);
            Draw(graph, ZfxStep.AirLight, lit, TextureHandle.nullHandle, fullSize, size);
            return lit;
        }

        private void RecordTrace(RenderGraph graph, TextureHandle color, TextureHandle halfDepth, TextureHandle normal, TextureHandle previousDepth,
            ZfxHistory.Buffers written, ZfxHistory.Buffers previous, out TextureHandle light, out TextureHandle shadow)
        {
            light = Create(graph, halfSize, GraphicsFormat.R16G16B16A16_SFloat, "_Zfx Traced Light");
            shadow = Create(graph, halfSize, GraphicsFormat.R8G8B8A8_UNorm, "_Zfx Traced Shadow");
            Read(ZfxShaderIds.Source, color);
            Read(ZfxShaderIds.HalfDepth, halfDepth);
            Read(ZfxShaderIds.HalfNormal, normal);
            Read(ZfxShaderIds.Emission, surfaces.Emission);
            Draw(graph, ZfxStep.Trace, light, shadow, fullSize, halfSize);

            TextureHandle steadyLight = graph.ImportTexture(written.Light!);
            TextureHandle steadyShadow = graph.ImportTexture(written.Shadow!);
            Read(ZfxShaderIds.HalfDepth, halfDepth);
            Read(ZfxShaderIds.Light, light);
            Read(ZfxShaderIds.Shadow, shadow);
            Read(ZfxShaderIds.History, graph.ImportTexture(previous.Light!));
            Read(ZfxShaderIds.Reflection, graph.ImportTexture(previous.Shadow!));
            Read(ZfxShaderIds.HistoryDepth, previousDepth);
            ReadSurfaces();
            Draw(graph, ZfxStep.Temporal, steadyLight, steadyShadow, fullSize, halfSize);
            light = steadyLight;
            shadow = steadyShadow;

            for (int pass = 0; pass < budget.DenoisePasses; pass++)
            {
                TextureHandle smoothLight = Create(graph, halfSize, GraphicsFormat.R16G16B16A16_SFloat, "_Zfx Smooth Light");
                TextureHandle smoothShadow = Create(graph, halfSize, GraphicsFormat.R8G8B8A8_UNorm, "_Zfx Smooth Shadow");
                Read(ZfxShaderIds.HalfDepth, halfDepth);
                Read(ZfxShaderIds.HalfNormal, normal);
                Read(ZfxShaderIds.Light, light);
                Read(ZfxShaderIds.Shadow, shadow);
                Draw(graph, ZfxStep.Denoise, smoothLight, smoothShadow, fullSize, new Vector4(1 << pass, pass == 0 ? 1f : 0f, 0f, 0f));
                light = smoothLight;
                shadow = smoothShadow;
            }
        }

        private TextureHandle RecordReflections(RenderGraph graph, TextureHandle color, TextureHandle halfDepth, TextureHandle normal, TextureHandle shadow, TextureHandle previousDepth,
            ZfxHistory.Buffers written, ZfxHistory.Buffers previous)
        {
            TextureHandle traced = Create(graph, halfSize, GraphicsFormat.R16G16B16A16_SFloat, "_Zfx Traced Reflection");
            Read(ZfxShaderIds.Source, color);
            Read(ZfxShaderIds.HalfDepth, halfDepth);
            Read(ZfxShaderIds.HalfNormal, normal);
            Read(ZfxShaderIds.Shadow, shadow);
            ReadSurfaces();
            Draw(graph, ZfxStep.Reflection, traced, TextureHandle.nullHandle, fullSize, halfSize);

            TextureHandle resolved = graph.ImportTexture(written.Reflection!);
            Read(ZfxShaderIds.HalfDepth, halfDepth);
            Read(ZfxShaderIds.Reflection, traced);
            Read(ZfxShaderIds.History, graph.ImportTexture(previous.Reflection!));
            Read(ZfxShaderIds.HistoryDepth, previousDepth);
            ReadSurfaces();
            Draw(graph, ZfxStep.ReflectionResolve, resolved, TextureHandle.nullHandle, fullSize, halfSize);
            return resolved;
        }

        private TextureHandle RecordScreen(RenderGraph graph, ZfxStep step, TextureHandle color, TextureHandle depth, GraphicsFormat format)
        {
            TextureHandle target = Create(graph, fullSize, format, "_Zfx Screen");
            Read(ZfxShaderIds.Source, color);
            Read(ZfxShaderIds.Depth, depth);
            Draw(graph, step, target, TextureHandle.nullHandle, fullSize, fullSize);
            return target;
        }

        private TextureHandle RecordMotion(RenderGraph graph, TextureHandle color, TextureHandle depth)
        {
            ReadSurfaces();
            return RecordScreen(graph, ZfxStep.Motion, color, depth, PictureFormat);
        }

        private TextureHandle RecordRays(RenderGraph graph, TextureHandle color, TextureHandle halfDepth)
        {
            Vector4 size = Halved(halfSize);
            TextureHandle rays = Create(graph, size, GraphicsFormat.R16_SFloat, "_Zfx Sun Rays");
            Read(ZfxShaderIds.Source, color);
            Read(ZfxShaderIds.HalfDepth, halfDepth);
            Draw(graph, ZfxStep.Rays, rays, TextureHandle.nullHandle, fullSize, size);
            return rays;
        }

        private TextureHandle RecordBloom(RenderGraph graph, TextureHandle color, Vector4 colorSize, Vector4 size, int mostLevels)
        {
            int levels = 0;
            while (levels < mostLevels && size.x > 8f && size.y > 8f)
            {
                bloomSizes[levels] = size;
                bloomLevels[levels] = Create(graph, size, GraphicsFormat.B10G11R11_UFloatPack32, "_Zfx Bloom");
                Read(ZfxShaderIds.Source, levels == 0 ? color : bloomLevels[levels - 1]);
                Draw(graph, levels == 0 ? ZfxStep.BloomFilter : ZfxStep.BloomDown, bloomLevels[levels], TextureHandle.nullHandle, colorSize, levels == 0 ? size : bloomSizes[levels - 1]);
                size = Halved(size);
                levels++;
            }
            TextureHandle wide = bloomLevels[levels - 1];
            for (int level = levels - 2; level >= 0; level--)
            {
                TextureHandle merged = Create(graph, bloomSizes[level], GraphicsFormat.B10G11R11_UFloatPack32, "_Zfx Bloom Spread");
                Read(ZfxShaderIds.Source, bloomLevels[level]);
                Read(ZfxShaderIds.Bloom, wide);
                Draw(graph, ZfxStep.BloomUp, merged, TextureHandle.nullHandle, fullSize, bloomSizes[level + 1]);
                wide = merged;
            }
            return wide;
        }

        private TextureHandle RecordFinish(RenderGraph graph, TextureHandle color, TextureHandle depth, TextureHandle halfDepth,
            TextureHandle bloom, TextureHandle rays, TextureHandle shafts, TextureHandle meter, TextureHandle clarity, GraphicsFormat format)
        {
            TextureHandle finished = Create(graph, fullSize, format, "_Zfx Finished");
            Read(ZfxShaderIds.Source, color);
            Read(ZfxShaderIds.Depth, depth);
            Read(ZfxShaderIds.Bloom, bloom);
            Read(ZfxShaderIds.Rays, rays);
            Read(ZfxShaderIds.Shafts, shafts);
            Read(ZfxShaderIds.Meter, meter);
            Read(ZfxShaderIds.ClarityFit, clarity);
            Read(ZfxShaderIds.HalfDepth, halfDepth);
            Draw(graph, ZfxStep.Finish, finished, TextureHandle.nullHandle, fullSize, fullSize);
            return finished;
        }

        private void Read(int id, TextureHandle texture) => inputs.Add((id, texture));

        private void Draw(RenderGraph graph, ZfxStep step, TextureHandle target, TextureHandle second, Vector4 sourceSize, Vector4 targetSize, TextureHandle third = default, TextureHandle fourth = default)
        {
            using (IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass(Names[(int)step], out ZfxDraw draw, Samplers[(int)step]))
            {
                draw.Begin(material, step, sourceSize, targetSize);
                foreach ((int id, TextureHandle texture) in inputs)
                {
                    if (!texture.IsValid())
                    {
                        draw.Bind(id, ZfxPlainTextures.For(id, slices > 1));
                        continue;
                    }
                    draw.Bind(id, texture);
                    builder.UseTexture(texture);
                }
                inputs.Clear();
                builder.SetRenderAttachment(target, 0);
                if (second.IsValid()) builder.SetRenderAttachment(second, 1);
                if (third.IsValid()) builder.SetRenderAttachment(third, 2);
                if (fourth.IsValid()) builder.SetRenderAttachment(fourth, 3);
                builder.AllowPassCulling(false);
                builder.SetRenderFunc<ZfxDraw>(ZfxDraw.Execute);
            }
        }

        private TextureHandle Create(RenderGraph graph, Vector4 size, GraphicsFormat format, string name) =>
            graph.CreateTexture(new TextureDesc((int)size.x, (int)size.y)
            {
                format = format,
                dimension = slices > 1 ? TextureDimension.Tex2DArray : TextureDimension.Tex2D,
                slices = slices,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                msaaSamples = MSAASamples.None,
                name = name
            });

        private static Vector4 SizeOf(int width, int height) => new Vector4(width, height, 1f / width, 1f / height);

        private static Vector4 Halved(Vector4 size) => SizeOf(Mathf.Max(1, (int)size.x / 2), Mathf.Max(1, (int)size.y / 2));

        public void Dispose()
        {
            history.Dispose();
            screenHistory.Dispose();
            if (material != null) CoreUtils.Destroy(material);
        }
    }
}
