// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;
using UnityEngine.XR;
using Zetori.GameCamera;
using Zetori.GameCamera.Cinema;
using Zetori.GameCamera.Vr;
using Zetori.Previews.Effects;
using Zetori.Shared;
using Zetori.Zfx.Effects.Engine.Drawing;
using Zetori.Zfx.Effects.Engine.Ground;
using Zetori.Zfx.Effects.Engine.Skins;
using Zetori.Zfx.Shaders;

namespace Zetori.Zfx.Effects.Engine
{
    internal sealed class EffectEngine : IDisposable
    {
        private const float DesktopTarget = 1f / 60f;
        private const float LowestHeadsetRate = 60f;

        private static EffectEngine? current;
        private static int previewBendFrame = -1;

        private readonly GameObject holder;
        private readonly EffectBudget budget = new EffectBudget();
        private readonly EffectLighting lighting = new EffectLighting();
        private readonly EffectLamps lamps = new EffectLamps();
        private readonly TaggedSkins skins = new TaggedSkins();
        private readonly RainFall rainFall = new RainFall();
        private readonly EffectPasses passes;

        internal EffectEngine()
        {
            holder = new GameObject("Zetori Effects") { hideFlags = HideFlags.DontSave };
            holder.AddComponent<EffectCloneMark>();
            UnityEngine.Object.DontDestroyOnLoad(holder);
            World = new EffectScene(holder.transform, EffectController.TuningOf);
            passes = new EffectPasses(World, skins);
            current = this;
        }

        internal EffectScene World { get; }

        internal bool IsDrawing => World.IsAlive || skins.IsWorn;

        internal static bool IsDrawnBy(Camera camera)
        {
            if (current == null || camera.cameraType != CameraType.Game || !current.World.IsAlive && !current.skins.IsWorn && !ParticleSkin.AnyWorn && !PreviewBends) return false;
            return camera.targetTexture == null || EffectStudio.Films(camera) || MapCinema.Films(camera) || CameraManager.camera is { IsAlive: true } output && camera == output.Camera;
        }

        internal static bool PreviewBends => Time.frameCount - previewBendFrame <= 1;

        internal static void BendForPreview() => previewBendFrame = Time.frameCount;

        internal void Step()
        {
            if (PictureClock.Paced) budget.Reset();
            else budget.Observe(Time.unscaledDeltaTime, TargetFrame());
            lighting.Apply(PictureClock.Step);
            skins.Step(PictureClock.Step, World.TuningOf(EffectGroup.TaggedPlayers));
            rainFall.Step(World, lighting.Rain, PictureClock.Step);
            World.Step(Time.deltaTime, Viewer(), budget.Detail, !ZfxController.LampsLit, !ZfxController.LampsLit);
            lamps.Apply(World.Glows, ZfxController.LitLamps, World.Viewer);
            EffectShade.Apply(ZfxController.Shade);
        }

        public void Dispose()
        {
            if (current == this) current = null;
            passes.Dispose();
            World.Dispose();
            skins.Dispose();
            if (holder != null) UnityEngine.Object.Destroy(holder);
        }

        private static float TargetFrame() => VrCameraRig.HeadsetActive ? 1f / Mathf.Max(LowestHeadsetRate, XRDevice.refreshRate) : DesktopTarget;

        private static Vector3 Viewer()
        {
            GTPlayer? player = GTPlayer.Instance;
            if (VrCameraRig.HeadsetActive && player != null && player.mainCamera != null) return player.mainCamera.transform.position;
            CameraWrapper? output = CameraManager.camera;
            if (output != null && output.IsAlive) return output.Transform.position;
            return player != null ? player.transform.position : Vector3.zero;
        }
    }
}
