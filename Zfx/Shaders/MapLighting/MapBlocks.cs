// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Zetori.Zfx.Shaders.MapLighting
{
    internal sealed class MapBlocks : IDisposable
    {
        private const int PixelsPerBlock = 2;
        private const float HalfSize = MapGrid.BlocksWide * MapGrid.BlockSize * 0.5f;

        private static readonly (Vector3 Forward, Vector3 Up)[] Views =
        {
            (Vector3.down, Vector3.forward), (Vector3.right, Vector3.up), (Vector3.forward, Vector3.up)
        };

        private readonly Camera camera;
        private readonly BlockPass pass;
        private readonly List<bool> wereOff = new List<bool>();
        private RTHandle? shown;
        private RTHandle? hidden;
        private RenderTexture? screen;
        private int view;
        private bool complete;

        internal MapBlocks(Shader shader)
        {
            pass = new BlockPass(shader);
            var holder = new GameObject("Zetori ZFX Blocks") { hideFlags = HideFlags.HideAndDontSave };
            camera = holder.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = HalfSize;
            camera.aspect = 1f;
            camera.nearClipPlane = 0f;
            camera.farClipPlane = HalfSize * 2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.useOcclusionCulling = false;
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.requiresDepthTexture = false;
            data.requiresColorTexture = false;
            data.allowXRRendering = false;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        internal Texture? Colour => complete ? shown?.rt : null;

        internal bool Drawing { get; private set; }

        internal static Vector4 StartOf(GridStep origin) => new Vector4(origin.X, origin.Y, origin.Z, 0f) * MapGrid.ProbeSize;

        internal void Begin()
        {
            Drawing = true;
            view = 0;
        }

        internal bool Advance(GridStep origin, int layers, IReadOnlyList<Renderer> excluded)
        {
            if (!Drawing) return false;
            Allocate();
            if (view == 0) Clear(hidden!.rt);
            Draw(StartOf(origin), layers, excluded);
            view++;
            if (view < Views.Length) return false;
            (shown, hidden) = (hidden, shown);
            Drawing = false;
            complete = true;
            return true;
        }

        internal void Forget()
        {
            complete = false;
            Drawing = false;
        }

        private void Draw(Vector4 start, int layers, IReadOnlyList<Renderer> excluded)
        {
            (Vector3 forward, Vector3 up) = Views[view];
            Vector3 middle = (Vector3)start + new Vector3(MapGrid.BlocksWide, MapGrid.BlocksHigh, MapGrid.BlocksWide) * (MapGrid.BlockSize * 0.5f);
            camera.cullingMask = layers;
            camera.transform.SetPositionAndRotation(middle - forward * HalfSize, Quaternion.LookRotation(forward, up));
            pass.Aim(hidden!, start);
            Hide(excluded);
            try { RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = screen }); }
            finally { Show(excluded); }
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera rendering)
        {
            if (rendering == camera) camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
        }

        private void Allocate()
        {
            shown ??= Create();
            hidden ??= Create();
            if (screen != null) return;
            int side = MapGrid.BlocksWide * PixelsPerBlock;
            screen = new RenderTexture(side, side, 24, GraphicsFormat.R8G8B8A8_SRGB) { name = "_Zetori Blocks Screen", hideFlags = HideFlags.HideAndDontSave };
        }

        private static RTHandle Create() => RTHandles.Alloc(MapGrid.BlocksWide, MapGrid.BlocksHigh, slices: MapGrid.BlocksWide, colorFormat: GraphicsFormat.R8G8B8A8_UNorm,
            dimension: TextureDimension.Tex3D, enableRandomWrite: true, filterMode: FilterMode.Point, wrapMode: TextureWrapMode.Clamp, name: "_Zetori Blocks");

        private static void Clear(RenderTexture blocks)
        {
            RenderTexture before = RenderTexture.active;
            Graphics.SetRenderTarget(blocks, 0, CubemapFace.Unknown, -1);
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = before;
        }

        private void Hide(IReadOnlyList<Renderer> excluded)
        {
            wereOff.Clear();
            for (int i = 0; i < excluded.Count; i++)
            {
                Renderer renderer = excluded[i];
                wereOff.Add(renderer != null && renderer.forceRenderingOff);
                if (renderer != null) renderer.forceRenderingOff = true;
            }
        }

        private void Show(IReadOnlyList<Renderer> excluded)
        {
            for (int i = excluded.Count - 1; i >= 0; i--)
                if (excluded[i] != null) excluded[i].forceRenderingOff = wereOff[i];
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            shown?.Release();
            hidden?.Release();
            CoreUtils.Destroy(screen);
            if (camera != null) UnityEngine.Object.Destroy(camera.gameObject);
        }
    }
}
