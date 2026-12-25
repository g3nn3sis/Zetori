// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Zetori.GameCamera.Vr.Preview;
using Zetori.Shared;

namespace Zetori.GameCamera.Feed
{
    internal sealed class CameraFeed : IDisposable
    {
        private const string FeedName = "_Zetori Camera Feed";
        private const int Width = 640;
        private const int Height = 360;
        private const int DepthBits = 16;
        private const int PatienceFrames = 3;
        private const float PicturesPerSecond = 24f;

        private static readonly Rect Whole = new Rect(0f, 0f, 1f, 1f);
        private static CameraFeed? current;

        private readonly RenderTexture copy = new RenderTexture(Width, Height, 0) { name = FeedName };
        private readonly CameraFeedPass pass;
        private readonly Cadence cadence = new Cadence(PicturesPerSecond);
        private Camera? shotCamera;
        private RenderTexture? filmed;
        private Texture shown;
        private int wantedAt = -PatienceFrames;
        private float aspect = (float)Width / Height;
        private bool filled;

        internal CameraFeed()
        {
            shown = copy;
            pass = new CameraFeedPass(copy);
            Show = TryShow;
            current = this;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        internal const float Aspect = (float)Width / Height;

        internal Thumbnail Show { get; }

        internal Texture Picture => copy;

        private bool Wanted => Time.frameCount - wantedAt < PatienceFrames;

        internal static bool WantsHiddenShot => current is { Wanted: true };

        internal static bool Films(Camera camera) => current is { } feed && feed.shotCamera != null && feed.shotCamera == camera;

        internal static bool Copies(Camera camera) => current is { Wanted: true } && !VrPreview.MouseDriven && IsOutput(camera);

        private static bool IsOutput(Camera camera) => CameraManager.camera is { IsAlive: true } output && output.Camera == camera;

        internal void Tick()
        {
            CameraShotView? shot = Wanted && VrPreview.MouseDriven ? CameraManager.HiddenShot : null;
            if (shot is not { } view || CameraManager.camera is not { IsAlive: true } output)
            {
                if (shotCamera != null) shotCamera.enabled = false;
                return;
            }
            Camera camera = shotCamera != null ? shotCamera : shotCamera = CreateCamera(output.Camera);
            camera.transform.SetPositionAndRotation(view.Pose.position, view.Pose.rotation);
            camera.fieldOfView = view.FieldOfView;
            camera.cullingMask = view.Layers;
            camera.enabled = cadence.Due(Time.unscaledTime);
            shown = filmed!;
            aspect = Aspect;
            filled = true;
        }

        private Camera CreateCamera(Camera source)
        {
            var holder = new GameObject(FeedName);
            UnityEngine.Object.DontDestroyOnLoad(holder);
            var camera = holder.AddComponent<Camera>();
            camera.CopyFrom(source);
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            filmed = new RenderTexture(Width, Height, DepthBits) { name = FeedName };
            camera.targetTexture = filmed;
            return camera;
        }

        private bool TryShow(out Texture texture, out Rect uv, out float shownAspect)
        {
            if (!Wanted) filled = false;
            wantedAt = Time.frameCount;
            texture = shown;
            uv = Whole;
            shownAspect = aspect;
            return filled;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (!Copies(camera)) return;
            pass.Copying = cadence.Due(Time.unscaledTime);
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
            if (!pass.Copying) return;
            shown = copy;
            aspect = camera.aspect;
            filled = true;
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            if (current == this) current = null;
            if (shotCamera != null)
            {
                shotCamera.targetTexture = null;
                UnityEngine.Object.Destroy(shotCamera.gameObject);
            }
            pass.Dispose();
            Discard(copy);
            if (filmed != null) Discard(filmed);
        }

        private static void Discard(RenderTexture texture)
        {
            texture.Release();
            UnityEngine.Object.Destroy(texture);
        }
    }
}
