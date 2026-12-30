// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using Zetori.Shared;
using Zetori.Zfx.Shaders.Cover;
using Zetori.Zfx.Shaders.Rendering;

namespace Zetori.Zfx.Shaders.MapLighting
{
    internal sealed class MapProbes : IDisposable
    {
        private const int Sides = 6;
        private const int Probes = MapGrid.ProbesWide * MapGrid.ProbesHigh * MapGrid.ProbesWide;
        private const float SuddenChange = 0.12f;
        private const float SteadyBlendPerRay = 0.005f;
        private const float SettlingBlend = 0.5f;
        private const int SeedCycle = 4096;

        private readonly ComputeShader shader;
        private readonly int gather;
        private readonly int shift;
        private readonly int mark;
        private readonly int count;
        private readonly int cells;
        private readonly GraphicsBuffer list = new GraphicsBuffer(GraphicsBuffer.Target.Append, Probes, sizeof(uint));
        private readonly GraphicsBuffer length = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 1, sizeof(uint));
        private readonly GraphicsBuffer groups = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 3, sizeof(uint));
        private readonly CommandBuffer commands = new CommandBuffer { name = "ZFX Map Light" };
        private readonly LightSchedule schedule = new LightSchedule();
        private RenderTexture? light;
        private RenderTexture? work;
        private RenderTexture? cellMap;
        private int seed;
        private Vector4 lastLight;

        internal MapProbes(ComputeShader shader)
        {
            this.shader = shader;
            gather = shader.FindKernel("Gather");
            shift = shader.FindKernel("Shift");
            mark = shader.FindKernel("Mark");
            count = shader.FindKernel("Count");
            cells = shader.FindKernel("Cells");
        }

        internal Texture? Light => light;

        internal void Move(GridStep moved, bool jumped)
        {
            Allocate();
            commands.Clear();
            commands.SetComputeIntParams(shader, MapLightIds.Shift, moved.X, moved.Y, moved.Z, jumped ? 1 : 0);
            commands.SetComputeTextureParam(shader, shift, ZfxShaderIds.MapProbes, light);
            commands.SetComputeTextureParam(shader, shift, MapLightIds.Written, work);
            commands.DispatchCompute(shader, shift, MapGrid.ProbesWide / 8, MapGrid.ProbesHigh / 4, MapGrid.ProbesWide * Sides / 8);
            commands.CopyTexture(work, light);
            Graphics.ExecuteCommandBuffer(commands);
            schedule.Restart();
        }

        internal void Choose(Texture blocks)
        {
            commands.Clear();
            commands.SetBufferCounterValue(list, 0);
            commands.SetComputeTextureParam(shader, mark, ZfxShaderIds.MapBlocks, blocks);
            commands.SetComputeTextureParam(shader, mark, MapLightIds.Written, work);
            commands.SetComputeBufferParam(shader, mark, MapLightIds.Found, list);
            commands.DispatchCompute(shader, mark, Probes / 8, 1, 1);
            commands.CopyTexture(work, light);
            commands.CopyCounterValue(list, length, 0);
            commands.SetComputeBufferParam(shader, count, MapLightIds.Count, length);
            commands.SetComputeBufferParam(shader, count, MapLightIds.Groups, groups);
            commands.DispatchCompute(shader, count, 1, 1, 1);
            commands.SetComputeTextureParam(shader, cells, ZfxShaderIds.MapBlocks, blocks);
            commands.SetComputeTextureParam(shader, cells, MapLightIds.CellsWritten, cellMap);
            commands.DispatchCompute(shader, cells, MapGrid.ProbesWide / 8, MapGrid.ProbesHigh / 4, MapGrid.ProbesWide / 8);
            Graphics.ExecuteCommandBuffer(commands);
        }

        private bool ChangedSuddenly(in ZfxEnvironment environment)
        {
            Vector4 now = (Vector4)environment.SunColor * OwnLightStrength.Sun(environment);
            now.w = OwnLightStrength.Sky(environment) * environment.SkyBrightness;
            now += (Vector4)environment.LightDirection;
            bool sudden = (now - lastLight).magnitude > SuddenChange;
            lastLight = now;
            return sudden;
        }

        internal void Advance(Texture blocks, Vector4 start, in ZfxEnvironment environment, int rays, float glow)
        {
            if (light == null || environment.SkyMap == null) return;
            if (ChangedSuddenly(environment)) schedule.Restart();
            schedule.Advance(PictureClock.Paced);
            commands.Clear();
            SetSurroundings(environment);
            commands.SetComputeVectorParam(shader, ZfxShaderIds.GridStart, start);
            commands.SetComputeTextureParam(shader, gather, ZfxShaderIds.MapBlocks, blocks);
            commands.SetComputeTextureParam(shader, gather, ZfxShaderIds.MapProbes, light);
            commands.SetComputeTextureParam(shader, gather, MapLightIds.Written, work);
            commands.SetComputeTextureParam(shader, gather, MapLightIds.Cells, cellMap);
            commands.SetComputeBufferParam(shader, gather, MapLightIds.List, list);
            commands.SetComputeBufferParam(shader, gather, MapLightIds.Count, length);
            for (int step = 0; step < schedule.Steps; step++)
            {
                seed = (seed + 1) % SeedCycle;
                commands.SetComputeIntParam(shader, MapLightIds.Part, (schedule.First + step) % LightSchedule.ProbeParts);
                commands.SetComputeVectorParam(shader, MapLightIds.Gather, new Vector4(rays, schedule.Settling ? SettlingBlend : SteadyBlendPerRay * rays, seed, glow));
                commands.DispatchCompute(shader, gather, groups, 0);
            }
            commands.CopyTexture(work, light);
            Graphics.ExecuteCommandBuffer(commands);
        }

        private void SetSurroundings(in ZfxEnvironment environment)
        {
            Vector3 toward = environment.LightDirection;
            Color sun = environment.SunColor;
            bool sunCovered = environment.SunCover != null && environment.SunVisibility > ZfxView.LeastSunVisibility;
            commands.SetComputeTextureParam(shader, gather, ZfxShaderIds.SkyMap, environment.SkyMap);
            commands.SetComputeVectorParam(shader, ZfxShaderIds.Sky, new Vector4(environment.SkyDistance, environment.SkyBrightness, environment.SkyRotation, 0f));
            commands.SetComputeVectorParam(shader, ZfxShaderIds.SunDirection, new Vector4(toward.x, toward.y, toward.z, environment.SunVisibility));
            commands.SetComputeVectorParam(shader, ZfxShaderIds.SunColor, new Vector4(sun.r, sun.g, sun.b, 1f));
            commands.SetComputeVectorParam(shader, ZfxShaderIds.Own, new Vector4(1f, OwnLightStrength.Sun(environment), OwnLightStrength.Sky(environment), 0f));
            commands.SetComputeVectorParam(shader, ZfxShaderIds.Shaft, new Vector4(0f, 0f, 0f, sunCovered ? 1f : 0f));
            commands.SetComputeVectorParam(shader, ZfxShaderIds.WorldShadow, new Vector4(0f, 1f, 0.5f / CoverSpan.Near.HalfSize, CoverSpan.Near.DepthRange));
            commands.SetComputeVectorParam(shader, ZfxShaderIds.FarCover, new Vector4(0.5f / CoverSpan.FarSun.HalfSize, CoverSpan.FarSun.DepthRange, environment.FarSunCover != null ? 1f : 0f, environment.FarSkyCover != null ? 1f : 0f));
            commands.SetComputeVectorParam(shader, ZfxShaderIds.Rain, new Vector4(0f, 0f, environment.SkyCover != null ? 1f : 0f, 0f));
            SetCover(ZfxShaderIds.SunCover, ZfxShaderIds.SunMap, environment.SunCover, environment.SunCoverMatrix);
            SetCover(ZfxShaderIds.FarSunCover, ZfxShaderIds.FarSunMap, environment.FarSunCover, environment.FarSunMatrix);
            SetCover(ZfxShaderIds.SkyCover, ZfxShaderIds.SkyCoverMap, environment.SkyCover, environment.SkyCoverMatrix);
            SetCover(ZfxShaderIds.FarSkyCover, ZfxShaderIds.FarSkyMap, environment.FarSkyCover, environment.FarSkyMatrix);
        }

        private void SetCover(int texture, int map, Texture? cover, Matrix4x4 worldToMap)
        {
            commands.SetComputeTextureParam(shader, gather, texture, cover != null ? cover : Texture2D.blackTexture);
            commands.SetComputeMatrixParam(shader, map, worldToMap);
        }

        private void Allocate()
        {
            light = light != null ? light : Create(GraphicsFormat.R16G16B16A16_SFloat, Sides);
            work = work != null ? work : Create(GraphicsFormat.R16G16B16A16_SFloat, Sides);
            cellMap = cellMap != null ? cellMap : Create(GraphicsFormat.R32_SFloat, 1);
        }

        private static RenderTexture Create(GraphicsFormat format, int sides)
        {
            var texture = new RenderTexture(MapGrid.ProbesWide, MapGrid.ProbesHigh, 0, format)
            {
                name = "_Zetori Probes",
                dimension = TextureDimension.Tex3D,
                volumeDepth = MapGrid.ProbesWide * sides,
                enableRandomWrite = true,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.Create();
            return texture;
        }

        public void Dispose()
        {
            commands.Dispose();
            list.Dispose();
            length.Dispose();
            groups.Dispose();
            CoreUtils.Destroy(light);
            CoreUtils.Destroy(work);
            CoreUtils.Destroy(cellMap);
        }
    }
}
