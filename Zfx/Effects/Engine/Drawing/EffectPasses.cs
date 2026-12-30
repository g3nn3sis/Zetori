// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;
using Zetori.Base;
using Zetori.Zfx.Effects.Engine.Skins;
using Zetori.Zfx.Shaders;

namespace Zetori.Zfx.Effects.Engine.Drawing
{
    internal sealed class EffectPasses : IDisposable
    {
        private const string StereoKeyword = "ZFX_EFFECT_STEREO";

        private static readonly int ReadsDepth = Shader.PropertyToID("_ZfxEffectReadsDepth");

        private readonly EffectDepthPass depth = new EffectDepthPass();
        private readonly EffectBendPass bend = new EffectBendPass();
        private readonly EffectVeilPass veil = new EffectVeilPass();
        private readonly TaggedSkins skins;
        private readonly TaggedSkinPass skinBlank;
        private readonly TaggedSkinPass skinSurface;
        private readonly EffectScene world;

        internal EffectPasses(EffectScene world, TaggedSkins skins)
        {
            this.world = world;
            this.skins = skins;
            skinBlank = new TaggedSkinPass(skins, true);
            skinSurface = new TaggedSkinPass(skins, false);
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            Shader.DisableKeyword(StereoKeyword);
            EffectVeilPass.Clear();
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            try { Prepare(camera); }
            catch (Exception e) { Log.ExceptionOnce("effect-passes", e, "Preparing the effects for a camera failed"); }
        }

        private void Prepare(Camera camera)
        {
            if (RendersBothEyes(camera)) Shader.EnableKeyword(StereoKeyword);
            else Shader.DisableKeyword(StereoKeyword);
            bool shows = EffectEngine.IsDrawnBy(camera);
            Shader.SetGlobalFloat(ReadsDepth, shows ? 1f : 0f);
            EffectVeilPass.Clear();
            if (!shows) return;
            ScriptableRenderer renderer = camera.GetUniversalAdditionalCameraData().scriptableRenderer;
            renderer.EnqueuePass(depth);
            if (skins.IsWorn)
            {
                renderer.EnqueuePass(skinBlank);
                renderer.EnqueuePass(skinSurface);
            }
            if ((world.IsAlive || ParticleSkin.AnyWorn) && ZfxController.Relit) renderer.EnqueuePass(veil);
            if (world.Bends || EffectEngine.PreviewBends) renderer.EnqueuePass(bend);
        }

        private static bool RendersBothEyes(Camera camera) =>
            XRSettings.isDeviceActive
            && XRSettings.stereoRenderingMode == XRSettings.StereoRenderingMode.SinglePassInstanced
            && camera.targetTexture == null
            && (!camera.TryGetComponent(out UniversalAdditionalCameraData data) || data.allowXRRendering);
    }
}
