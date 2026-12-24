// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Zetori.Replay.Library
{
    internal static class ThumbnailCamera
    {
        private const string ObjectName = "_Zetori Thumbnail Camera";
        private const int DepthBits = 24;

        internal static byte[]? Photograph(int width, int height)
        {
            CameraWrapper? live = CameraManager.camera;
            if (live == null || !live.IsAlive) return null;
            var holder = new GameObject(ObjectName);
            var target = new RenderTexture(width, height, DepthBits) { name = ObjectName };
            try
            {
                Camera camera = Copy(holder, live.Camera, (float)width / height);
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) return null;
                RenderPipeline.SubmitRenderRequest(camera, request);
                return Encode(target);
            }
            finally
            {
                UnityEngine.Object.Destroy(holder);
                target.Release();
                UnityEngine.Object.Destroy(target);
            }
        }

        private static Camera Copy(GameObject holder, Camera source, float aspect)
        {
            Camera camera = holder.AddComponent<Camera>();
            camera.CopyFrom(source);
            camera.enabled = false;
            camera.targetTexture = null;
            camera.usePhysicalProperties = false;
            camera.ResetProjectionMatrix();
            camera.rect = new Rect(0f, 0f, 1f, 1f);
            camera.aspect = aspect;
            camera.fieldOfView = CameraManager.ShotFieldOfView;
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.allowXRRendering = false;
            data.renderPostProcessing = source.TryGetComponent(out UniversalAdditionalCameraData live) && live.renderPostProcessing;
            return camera;
        }

        private static byte[] Encode(RenderTexture source)
        {
            RenderTexture previous = RenderTexture.active;
            var image = new Texture2D(source.width, source.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = source;
                image.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
                image.Apply();
                return image.EncodeToPNG();
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.Destroy(image);
            }
        }
    }
}
