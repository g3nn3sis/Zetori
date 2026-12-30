// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Zetori.Shared.Assets;
using Zetori.Shared.Dynamics;
using Zetori.Zfx.Effects;

namespace Zetori.Previews.Effects
{
    internal sealed class EffectStudio : IDisposable
    {
        internal const float Aspect = 1.6f;
        private const string ObjectName = "_Zetori Effect Studio";
        private const int Height = 500;
        private const int DepthBits = 24;
        private const float Altitude = 600f;
        private const float FieldOfView = 26f;
        private const float ClosestFrame = 0.16f;
        private const float WidestFrame = 3f;
        private const float FirstFrame = 0.27f;
        private const float FrameMargin = 1.18f;
        private const float FirstMiddle = 0.11f;
        private const float ZoomRate = 4f;
        private const float ScanSeconds = 0.4f;
        private const float LookDown = 6f;
        private const float DrawnFirst = -95f;

        private static EffectStudio? current;

        private readonly List<Renderer> renderers = new List<Renderer>();
        private GameObject? holder;
        private Camera? camera;
        private RenderTexture? texture;
        private RenderTexture? picture;
        private Material? cutout;
        private EffectStage? stage;
        private float frame = FirstFrame;
        private float middle = FirstMiddle;
        private float nextScan;

        internal Texture? Picture => picture;

        internal string Name => stage?.Name ?? string.Empty;

        internal bool Several => stage is { Count: > 1 };

        internal bool Listing => stage == null || stage.Listing;

        internal static bool Films(Camera filming) => current is { } studio && studio.camera != null && studio.camera == filming;

        internal void Skip(int step) => stage?.Skip(step);

        internal void Film(EffectGroup group, in EffectTuning tuning, float deltaTime)
        {
            if (camera == null) Create();
            current = this;
            stage!.Show(group, tuning, Pose.identity, 1f, deltaTime);
            if (camera!.enabled) Develop();
            Follow(deltaTime);
            Aim();
            camera!.enabled = true;
        }

        private void Develop()
        {
            if (cutout != null) Graphics.Blit(texture, picture, cutout);
            else Graphics.Blit(texture, picture);
        }

        private void Follow(float deltaTime)
        {
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + ScanSeconds;
                holder!.GetComponentsInChildren(false, renderers);
            }
            Vector3 origin = holder!.transform.position;
            float top = float.MinValue, bottom = float.MaxValue, side = 0f;
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || !renderer.enabled) continue;
                Bounds bounds = renderer.bounds;
                if (bounds.extents.sqrMagnitude < Mathf.Epsilon) continue;
                top = Mathf.Max(top, bounds.max.y - origin.y);
                bottom = Mathf.Min(bottom, bounds.min.y - origin.y);
                side = Mathf.Max(side, Mathf.Max(origin.x - bounds.min.x, bounds.max.x - origin.x));
            }
            if (top <= bottom) return;
            frame = Easing.Approach(frame, Mathf.Clamp(Mathf.Max(top - bottom, side * 2f / Aspect) * FrameMargin, ClosestFrame, WidestFrame), ZoomRate, deltaTime);
            middle = Easing.Approach(middle, (top + bottom) * 0.5f, ZoomRate, deltaTime);
        }

        private void Aim()
        {
            float distance = frame * 0.5f / Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
            Quaternion facing = Quaternion.Euler(LookDown, 0f, 0f);
            camera!.transform.localPosition = Vector3.up * middle - facing * Vector3.forward * distance;
            camera.transform.localRotation = facing;
        }

        internal void Rest()
        {
            if (camera == null || !camera.enabled) return;
            camera.enabled = false;
            stage!.Hide();
        }

        private void Create()
        {
            holder = new GameObject(ObjectName);
            UnityEngine.Object.DontDestroyOnLoad(holder);
            holder.transform.position = Vector3.up * Altitude;
            stage = new EffectStage(holder.transform);
            texture = new RenderTexture(Mathf.RoundToInt(Height * Aspect), Height, DepthBits) { name = ObjectName };
            picture = new RenderTexture(texture.width, Height, 0) { name = ObjectName };
            Shader? shader = ShaderLibrary.Find(ShaderLibrary.Cutout);
            if (shader != null) cutout = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            var eye = new GameObject("eye");
            eye.transform.SetParent(holder.transform, false);
            camera = eye.AddComponent<Camera>();
            camera.enabled = false;
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.targetTexture = texture;
            camera.depth = DrawnFirst;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.allowHDR = false;
            camera.fieldOfView = FieldOfView;
            camera.nearClipPlane = 0.02f;
            camera.farClipPlane = 24f;
            camera.useOcclusionCulling = false;
            camera.GetUniversalAdditionalCameraData().allowXRRendering = false;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera filming) => stage?.SetHiddenFromView(filming != camera);

        public void Dispose()
        {
            if (current == this) current = null;
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            stage?.Dispose();
            if (camera != null) camera.targetTexture = null;
            if (holder != null) UnityEngine.Object.Destroy(holder);
            if (cutout != null) UnityEngine.Object.Destroy(cutout);
            Discard(texture);
            Discard(picture);
        }

        private static void Discard(RenderTexture? texture)
        {
            if (texture == null) return;
            texture.Release();
            UnityEngine.Object.Destroy(texture);
        }
    }
}
