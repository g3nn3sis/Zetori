// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Zetori.GameCamera.Vr;
using Zetori.Player;
using Zetori.Shared.Assets;
using Zetori.Zfx.Shaders.Looks;
using Zetori.Zfx.Shaders.Rendering;

namespace Zetori.Previews
{
    internal sealed class StudioCamera : IDisposable
    {
        internal const int Width = 640;
        internal const int Height = 360;
        private const string ObjectName = "_Zetori Look Studio";
        private const int DepthBits = 24;
        private const float FieldOfView = 58f;
        private const float NearClip = 0.12f;

        private static Camera? studio;

        private readonly GameObject holder;
        private readonly Camera camera;
        private readonly RenderTexture target;
        private readonly List<Renderer> own = new List<Renderer>();
        private readonly List<bool> wereOff = new List<bool>();
        private ZfxView? view;
        private bool drawsLook;

        internal StudioCamera(Camera source)
        {
            holder = new GameObject(ObjectName);
            UnityEngine.Object.DontDestroyOnLoad(holder);
            camera = holder.AddComponent<Camera>();
            camera.CopyFrom(source);
            camera.enabled = false;
            camera.targetTexture = null;
            camera.usePhysicalProperties = false;
            camera.ResetProjectionMatrix();
            camera.rect = new Rect(0f, 0f, 1f, 1f);
            camera.aspect = (float)Width / Height;
            camera.fieldOfView = FieldOfView;
            camera.nearClipPlane = NearClip;
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.allowXRRendering = false;
            data.renderPostProcessing = false;
            target = new RenderTexture(Width, Height, DepthBits) { name = ObjectName };
            studio = camera;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        internal Texture Picture => target;

        internal Vector3 Position => camera.transform.position;

        internal int Layers => camera.cullingMask;

        internal float FarClip => camera.farClipPlane;

        internal static bool Is(Camera rendering) => studio != null && rendering == studio;

        internal void Stand(Pose pose) => camera.transform.SetPositionAndRotation(pose.position, pose.rotation);

        internal void Forget() => view?.Forget();

        internal void Configure(ZfxLook look, in ZfxEnvironment surroundings, Texture grade, bool wanted)
        {
            drawsLook = wanted;
            if (!wanted) return;
            if (view == null)
            {
                Shader? shader = ShaderLibrary.Find(ShaderLibrary.Zfx);
                if (shader == null)
                {
                    drawsLook = false;
                    return;
                }
                view = new ZfxView(shader, ShaderLibrary.Find(ShaderLibrary.Surface));
            }
            bool readsSurfaces = ZfxBudget.ReadsSurfaces(ZfxQuality.Balanced, VrCameraRig.HeadsetActive, look.Uses(ZfxControl.OwnLight));
            view.HoldStill();
            view.Configure(look, ZfxQuality.Balanced, true, readsSurfaces, false, surroundings, grade);
        }

        internal void Render()
        {
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            HideOwnRig();
            try { RenderPipeline.SubmitRenderRequest(camera, request); }
            finally { ShowOwnRig(); }
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera rendering)
        {
            if (rendering == camera && drawsLook && view != null) camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(view);
        }

        private void HideOwnRig()
        {
            own.Clear();
            wereOff.Clear();
            VRRig? local = NetworkedPlayerManager.LocalRig;
            if (local == null) return;
            local.GetComponentsInChildren(false, own);
            foreach (Renderer renderer in own)
            {
                wereOff.Add(renderer.forceRenderingOff);
                renderer.forceRenderingOff = true;
            }
        }

        private void ShowOwnRig()
        {
            for (int i = 0; i < own.Count; i++)
                if (own[i] != null) own[i].forceRenderingOff = wereOff[i];
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            studio = null;
            view?.Dispose();
            target.Release();
            UnityEngine.Object.Destroy(target);
            if (holder != null) UnityEngine.Object.Destroy(holder);
        }
    }
}
