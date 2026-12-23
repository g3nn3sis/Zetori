// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Zetori.Zfx.Shaders.Cover
{
    internal sealed class CoverMap : IDisposable
    {
        private const float SteepestUp = 0.99f;

        private readonly Camera camera;
        private readonly CoverSpan span;
        private readonly List<bool> wereOff = new List<bool>();
        private readonly CoverShellPass shells = new CoverShellPass();
        private RenderTexture? target;
        private bool drawn;

        internal CoverMap(string name, CoverSpan span)
        {
            this.span = span;
            var holder = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
            camera = holder.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = span.HalfSize;
            camera.aspect = 1f;
            camera.nearClipPlane = 0f;
            camera.farClipPlane = span.DepthRange;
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

        internal Texture? Texture => drawn ? target : null;

        internal Matrix4x4 WorldToMap { get; private set; }

        internal void Render(Vector3 centre, Vector3 toward, int resolution, int layers, IReadOnlyList<Renderer> excluded)
        {
            drawn = false;
            camera.cullingMask = layers;
            RenderTexture destination = Target(resolution);
            Aim(centre, toward.normalized, 2f * span.HalfSize / resolution);
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = destination };
            Hide(excluded);
            try { RenderPipeline.SubmitRenderRequest(camera, request); }
            finally { Show(excluded); }
            WorldToMap = GL.GetGPUProjectionMatrix(camera.projectionMatrix, true) * camera.worldToCameraMatrix;
            drawn = true;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera rendering)
        {
            if (rendering == camera) camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(shells);
        }

        private RenderTexture Target(int resolution)
        {
            if (target != null && target.width == resolution) return target;
            Release();
            target = new RenderTexture(resolution, resolution, 24, RenderTextureFormat.Depth)
            {
                name = camera.name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            target.Create();
            return target;
        }

        private void Aim(Vector3 centre, Vector3 toward, float texel)
        {
            Vector3 up = Mathf.Abs(toward.y) > SteepestUp ? Vector3.forward : Vector3.up;
            Quaternion facing = Quaternion.LookRotation(-toward, up);
            Vector3 local = Quaternion.Inverse(facing) * centre;
            local.x = Mathf.Round(local.x / texel) * texel;
            local.y = Mathf.Round(local.y / texel) * texel;
            camera.transform.SetPositionAndRotation(facing * local + toward * (span.DepthRange * 0.5f), facing);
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

        private void Release()
        {
            drawn = false;
            if (target == null) return;
            target.Release();
            UnityEngine.Object.Destroy(target);
            target = null;
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            Release();
            if (camera != null) UnityEngine.Object.Destroy(camera.gameObject);
        }
    }
}
