// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using Zetori.Shared.Assets;

namespace Zetori.Sky.Live.Rendering
{
    internal sealed class LiveSkyMaps : IDisposable
    {
        private const int FirstPass = 2;
        private const int NoisePass = FirstPass;
        private const int AirPass = FirstPass + 1;
        private const int GalaxyPass = FirstPass + 2;
        private const int CloudPass = FirstPass + 3;
        private const int MapPass = FirstPass + 4;
        private const int PeakPass = FirstPass + 5;
        private const int PeakWidth = 4096;
        private const int PeakHeight = 512;
        private const int PeakColumn = 16;
        private const float PeakFade = 2f;
        private const int NoiseSize = 96;
        private const int CloudSize = 1536;
        private const int CloudTiles = 8;
        private const int AllTiles = CloudTiles * CloudTiles;
        private const int MapWidth = 256;
        private const int MapHeight = 128;

        private readonly CommandBuffer commands = new CommandBuffer { name = "Zetori Live Sky" };
        private readonly RenderTexture?[] clouds = new RenderTexture?[3];
        private Material? material;
        private RenderTexture? noise;
        private RenderTexture? air;
        private RenderTexture? galaxy;
        private RenderTexture? map;
        private RenderTexture? peaks;
        private int peakColumns;
        private float peakShare;
        private float galaxySeed = float.NaN;
        private int tile;
        private int newest;
        private bool cloudsReady;

        internal Texture? Map => map;

        internal float PeakShare => peakShare;

        internal float CloudBlend => cloudsReady ? tile / (float)AllTiles : 0f;

        internal bool Prepare()
        {
            if (material == null)
            {
                Shader? shader = ShaderLibrary.Find(ShaderLibrary.SkyMap);
                if (shader == null) return false;
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (Ready(noise) && Ready(air) && Ready(galaxy) && Ready(map) && Ready(peaks) && Array.TrueForAll(clouds, Ready)) return true;
            Release();
            noise = Create(NoiseSize, NoiseSize, GraphicsFormat.R8G8B8A8_UNorm, "Noise", TextureWrapMode.Repeat, NoiseSize);
            air = Create(128, 192, GraphicsFormat.R16G16B16A16_SFloat, "Air", TextureWrapMode.Clamp);
            galaxy = Create(2048, 512, GraphicsFormat.B10G11R11_UFloatPack32, "Galaxy", TextureWrapMode.Repeat);
            for (int i = 0; i < clouds.Length; i++) clouds[i] = Create(CloudSize, CloudSize, GraphicsFormat.R16G16B16A16_SFloat, $"Clouds {i}", TextureWrapMode.Clamp);
            peaks = Create(PeakWidth, PeakHeight, GraphicsFormat.R8G8B8A8_UNorm, "Peaks", TextureWrapMode.Repeat);
            map = new RenderTexture(MapWidth, MapHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "_Zetori Live Map",
                useMipMap = true,
                autoGenerateMips = false,
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Repeat,
                hideFlags = HideFlags.HideAndDontSave
            };
            map.Create();
            BakeNoise();
            return true;
        }

        internal void Bake(in LiveSkyState state, float seed, int tiles, bool refreshMap)
        {
            commands.Clear();
            Shader.SetGlobalTexture(LiveSkyIds.Air, air);
            Shader.SetGlobalTexture(LiveSkyIds.Galaxy, galaxy);
            Draw(air!, AirPass);
            if (galaxySeed != seed)
            {
                galaxySeed = seed;
                Draw(galaxy!, GalaxyPass);
            }
            commands.SetGlobalVector(LiveSkyIds.CloudLight, state.CloudLight);
            commands.SetGlobalVector(LiveSkyIds.CloudColor, state.CloudColor);
            commands.SetGlobalVector(LiveSkyIds.Weather, state.Weather);
            DrawClouds(cloudsReady ? tiles : AllTiles);
            commands.SetGlobalTexture(LiveSkyIds.CloudsBefore, clouds[(newest + 2) % clouds.Length]);
            commands.SetGlobalTexture(LiveSkyIds.CloudsAfter, clouds[newest]);
            if (refreshMap) Draw(map!, MapPass);
            Submit();
            if (refreshMap) map!.GenerateMips();
        }

        internal void DrawPeaks(float deltaTime)
        {
            Shader.SetGlobalTexture(LiveSkyIds.Peaks, peaks);
            if (peakColumns * PeakColumn >= PeakWidth)
            {
                peakShare = Mathf.MoveTowards(peakShare, 1f, deltaTime / PeakFade);
                return;
            }
            commands.Clear();
            commands.SetRenderTarget(peaks);
            commands.SetGlobalVector(LiveSkyIds.Target, SizeOf(peaks!));
            commands.EnableScissorRect(new Rect(peakColumns * PeakColumn, 0f, PeakColumn, PeakHeight));
            commands.DrawProcedural(Matrix4x4.identity, material, PeakPass, MeshTopology.Triangles, 3);
            commands.DisableScissorRect();
            Submit();
            peakColumns++;
        }

        private void DrawClouds(int tiles)
        {
            RenderTexture target = clouds[(newest + 1) % clouds.Length]!;
            int size = CloudSize / CloudTiles;
            commands.SetRenderTarget(target);
            commands.SetGlobalVector(LiveSkyIds.Target, SizeOf(target));
            if (tiles >= AllTiles)
            {
                commands.DrawProcedural(Matrix4x4.identity, material, CloudPass, MeshTopology.Triangles, 3);
                if (!cloudsReady) commands.CopyTexture(target, clouds[newest]);
                tile = AllTiles;
            }
            for (int i = 0; i < tiles && tile < AllTiles; i++)
            {
                commands.EnableScissorRect(new Rect(tile % CloudTiles * size, tile / CloudTiles * size, size, size));
                commands.DrawProcedural(Matrix4x4.identity, material, CloudPass, MeshTopology.Triangles, 3);
                tile++;
            }
            commands.DisableScissorRect();
            if (tile < AllTiles) return;
            tile = 0;
            newest = (newest + 1) % clouds.Length;
            cloudsReady = true;
        }

        private void BakeNoise()
        {
            commands.Clear();
            commands.SetGlobalVector(LiveSkyIds.Target, SizeOf(noise!));
            for (int slice = 0; slice < NoiseSize; slice++)
            {
                commands.SetRenderTarget(new RenderTargetIdentifier(noise, 0, CubemapFace.Unknown, slice));
                commands.SetGlobalVector(LiveSkyIds.Weather, new Vector4(0f, 0f, 0f, (slice + 0.5f) / NoiseSize));
                commands.DrawProcedural(Matrix4x4.identity, material, NoisePass, MeshTopology.Triangles, 3);
            }
            Submit();
            material!.SetTexture(LiveSkyIds.Noise, noise);
        }

        private void Submit()
        {
            RenderTexture? active = RenderTexture.active;
            Graphics.ExecuteCommandBuffer(commands);
            RenderTexture.active = active;
        }

        private void Draw(RenderTexture target, int pass)
        {
            commands.SetRenderTarget(target);
            commands.SetGlobalVector(LiveSkyIds.Target, SizeOf(target));
            commands.DrawProcedural(Matrix4x4.identity, material, pass, MeshTopology.Triangles, 3);
        }

        private static Vector4 SizeOf(RenderTexture target) => new Vector4(target.width, target.height, 1f / target.width, 1f / target.height);

        private static bool Ready(RenderTexture? texture) => texture != null && texture.IsCreated();

        private static RenderTexture Create(int width, int height, GraphicsFormat format, string name, TextureWrapMode wrap, int depth = 1)
        {
            var descriptor = new RenderTextureDescriptor(width, height, format, 0)
            {
                dimension = depth > 1 ? TextureDimension.Tex3D : TextureDimension.Tex2D,
                volumeDepth = depth,
                msaaSamples = 1
            };
            var texture = new RenderTexture(descriptor)
            {
                name = $"_Zetori Live {name}",
                filterMode = FilterMode.Bilinear,
                wrapMode = wrap,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.Create();
            return texture;
        }

        private void Release()
        {
            Drop(ref noise);
            Drop(ref air);
            Drop(ref galaxy);
            Drop(ref map);
            Drop(ref peaks);
            peakColumns = 0;
            peakShare = 0f;
            for (int i = 0; i < clouds.Length; i++) Drop(ref clouds[i]);
            galaxySeed = float.NaN;
            cloudsReady = false;
            tile = 0;
            newest = 0;
        }

        private static void Drop(ref RenderTexture? texture)
        {
            if (texture != null)
            {
                texture.Release();
                UnityEngine.Object.Destroy(texture);
            }
            texture = null;
        }

        public void Dispose()
        {
            Release();
            commands.Release();
            if (material != null) UnityEngine.Object.Destroy(material);
            material = null;
        }
    }
}
