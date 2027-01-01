// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Shaders.Rendering
{
    internal static class ZfxShaderIds
    {
        internal static readonly int Source = Shader.PropertyToID("_ZfxSource");
        internal static readonly int Depth = Shader.PropertyToID("_ZfxDepth");
        internal static readonly int HalfDepth = Shader.PropertyToID("_ZfxHalfDepth");
        internal static readonly int HalfNormal = Shader.PropertyToID("_ZfxHalfNormal");
        internal static readonly int Light = Shader.PropertyToID("_ZfxLight");
        internal static readonly int Shadow = Shader.PropertyToID("_ZfxShadow");
        internal static readonly int History = Shader.PropertyToID("_ZfxHistory");
        internal static readonly int HistoryDepth = Shader.PropertyToID("_ZfxHistoryDepth");
        internal static readonly int Reflection = Shader.PropertyToID("_ZfxReflection");
        internal static readonly int Bloom = Shader.PropertyToID("_ZfxBloom");
        internal static readonly int Rays = Shader.PropertyToID("_ZfxRays");
        internal static readonly int Lut = Shader.PropertyToID("_ZfxLut");
        internal static readonly int SkyMap = Shader.PropertyToID("_ZfxSkyMap");
        internal static readonly int Shafts = Shader.PropertyToID("_ZfxShafts");
        internal static readonly int AirLight = Shader.PropertyToID("_ZfxAirLight");
        internal static readonly int GlowAround = Shader.PropertyToID("_ZfxGlowAround");
        internal static readonly int ClarityFit = Shader.PropertyToID("_ZfxClarityFit");
        internal static readonly int Room = Shader.PropertyToID("_ZfxRoom");
        internal static readonly int SunCover = Shader.PropertyToID("_ZfxSunCover");
        internal static readonly int SunMap = Shader.PropertyToID("_ZfxSunMap");
        internal static readonly int Shaft = Shader.PropertyToID("_ZfxShaft");
        internal static readonly int ShaftSteps = Shader.PropertyToID("_ZfxShaftSteps");
        internal static readonly int Albedo = Shader.PropertyToID("_ZfxAlbedo");
        internal static readonly int SurfaceNormal = Shader.PropertyToID("_ZfxSurfaceNormal");
        internal static readonly int Emission = Shader.PropertyToID("_ZfxEmission");
        internal static readonly int SurfaceDepth = Shader.PropertyToID("_ZfxSurfaceDepth");
        internal static readonly int SceneDepth = Shader.PropertyToID("_ZfxSceneDepth");
        internal static readonly int SurfaceSize = Shader.PropertyToID("_ZfxSurfaceSize");
        internal static readonly int Baked = Shader.PropertyToID("_ZfxBaked");
        internal static readonly int FarSunCover = Shader.PropertyToID("_ZfxFarSunCover");
        internal static readonly int FarSkyCover = Shader.PropertyToID("_ZfxFarSkyCover");
        internal static readonly int FarSunMap = Shader.PropertyToID("_ZfxFarSunMap");
        internal static readonly int FarSkyMap = Shader.PropertyToID("_ZfxFarSkyMap");
        internal static readonly int FarCover = Shader.PropertyToID("_ZfxFarCover");
        internal static readonly int SkyCover = Shader.PropertyToID("_ZfxSkyCover");
        internal static readonly int SkyCoverMap = Shader.PropertyToID("_ZfxSkyCoverMap");
        internal static readonly int GridStart = Shader.PropertyToID("_ZfxGridStart");
        internal static readonly int MapLight = Shader.PropertyToID("_ZfxMapLight");
        internal static readonly int MapBlocks = Shader.PropertyToID("_ZfxBlocks");
        internal static readonly int MapProbes = Shader.PropertyToID("_ZfxProbes");
        internal static readonly int Relief = Shader.PropertyToID("_ZfxRelief");
        internal static readonly int Kinds = Shader.PropertyToID("_ZfxKinds");
        internal static readonly int KindMasks = Shader.PropertyToID("_ZfxKindMasks");
        internal static readonly int KindShapes = Shader.PropertyToID("_ZfxKindShapes");
        internal static readonly int Layers = Shader.PropertyToID("_ZfxLayers");
        internal static readonly int Material = Shader.PropertyToID("_ZfxMaterial");
        internal static readonly int Own = Shader.PropertyToID("_ZfxOwn");
        internal static readonly int OwnFloor = Shader.PropertyToID("_ZfxOwnFloor");
        internal static readonly int Lamps = Shader.PropertyToID("_ZfxLamps");
        internal static readonly int LampColors = Shader.PropertyToID("_ZfxLampColors");
        internal static readonly int LampSettings = Shader.PropertyToID("_ZfxLampSettings");
        internal static readonly int PlayerMoves = Shader.PropertyToID("_ZfxPlayerMoves");
        internal static readonly int Meter = Shader.PropertyToID("_ZfxMeter");
        internal static readonly int WorldShadow = Shader.PropertyToID("_ZfxWorldShadow");
        internal static readonly int CloudShade = Shader.PropertyToID("_ZfxCloudShade");
        internal static readonly int Matter = Shader.PropertyToID("_ZfxMatter");
        internal static readonly int Air = Shader.PropertyToID("_ZfxAir");
        internal static readonly int Eye = Shader.PropertyToID("_ZfxEye");
        internal static readonly int SteadyNow = Shader.PropertyToID("_ZfxSteadyNow");
        internal static readonly int SteadyBefore = Shader.PropertyToID("_ZfxSteadyBefore");
        internal static readonly int Players = Shader.PropertyToID("_ZfxPlayers");
        internal static readonly int PlayerCount = Shader.PropertyToID("_ZfxPlayerCount");

        internal static readonly int Unproject = Shader.PropertyToID("_ZfxUnproject");
        internal static readonly int CameraToWorld = Shader.PropertyToID("_ZfxCameraToWorld");
        internal static readonly int WorldToCamera = Shader.PropertyToID("_ZfxWorldToCamera");
        internal static readonly int PreviousViewProjection = Shader.PropertyToID("_ZfxPreviousViewProjection");
        internal static readonly int SunUv = Shader.PropertyToID("_ZfxSunUv");

        internal static readonly int Size = Shader.PropertyToID("_ZfxSize");
        internal static readonly int HalfSize = Shader.PropertyToID("_ZfxHalfSize");
        internal static readonly int TargetSize = Shader.PropertyToID("_ZfxTargetSize");
        internal static readonly int Frame = Shader.PropertyToID("_ZfxFrame");
        internal static readonly int Sky = Shader.PropertyToID("_ZfxSky");
        internal static readonly int Trace = Shader.PropertyToID("_ZfxTrace");
        internal static readonly int Lighting = Shader.PropertyToID("_ZfxLighting");
        internal static readonly int SunDirection = Shader.PropertyToID("_ZfxSunDirection");
        internal static readonly int SunColor = Shader.PropertyToID("_ZfxSunColor");
        internal static readonly int Relight = Shader.PropertyToID("_ZfxRelight");
        internal static readonly int Reflect = Shader.PropertyToID("_ZfxReflect");
        internal static readonly int Surface = Shader.PropertyToID("_ZfxSurface");
        internal static readonly int Fog = Shader.PropertyToID("_ZfxFog");
        internal static readonly int FogColor = Shader.PropertyToID("_ZfxFogColor");
        internal static readonly int BloomSettings = Shader.PropertyToID("_ZfxBloomSettings");
        internal static readonly int BloomTint = Shader.PropertyToID("_ZfxBloomTint");
        internal static readonly int RaySettings = Shader.PropertyToID("_ZfxRaySettings");
        internal static readonly int Lens = Shader.PropertyToID("_ZfxLens");
        internal static readonly int FocusPull = Shader.PropertyToID("_ZfxFocusPull");
        internal static readonly int Focus = Shader.PropertyToID("_ZfxFocus");
        internal static readonly int Filter = Shader.PropertyToID("_ZfxFilter");
        internal static readonly int Gain = Shader.PropertyToID("_ZfxGain");
        internal static readonly int Veil = Shader.PropertyToID("_ZfxVeil");
        internal static readonly int Opaque = Shader.PropertyToID("_ZfxOpaque");
        internal static readonly int Uncovered = Shader.PropertyToID("_ZfxUncovered");
        internal static readonly int Rain = Shader.PropertyToID("_ZfxRain");
        internal static readonly int Soft = Shader.PropertyToID("_ZfxSoft");
        internal static readonly int Relit = Shader.PropertyToID("_ZfxRelit");
        internal static readonly int Fuse = Shader.PropertyToID("_ZfxFuse");
        internal static readonly int Finish = Shader.PropertyToID("_ZfxFinish");
        internal static readonly int Style = Shader.PropertyToID("_ZfxStyle");
        internal static readonly int StyleColor = Shader.PropertyToID("_ZfxStyleColor");
    }
}
