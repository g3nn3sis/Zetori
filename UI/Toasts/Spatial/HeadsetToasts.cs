// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.Hud;

namespace Zetori.UI.Toasts.Spatial
{
    internal sealed class HeadsetToasts : ObjectComponent
    {
        private const float Distance = 0.8f;
        private const float UnitMetres = 0.0012f;
        private const float MetresPerCentimetre = 0.01f;
        private const float ScreenDepthRatio = 1.5f;

        private readonly SpatialToastStack headsetStack = new SpatialToastStack(true, ToastRenderer.MaximumWidth);
        private readonly SpatialToastStack screenStack = new SpatialToastStack(true, ToastRenderer.MaximumWidth);
        private Transform? headsetRoot;
        private Transform? screenRoot;
        private Camera? headset;
        private Camera? screen;

        protected override void Awake()
        {
            base.Awake();
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        internal void LateUpdate()
        {
            try { Show(); }
            catch (Exception e) { Log.ExceptionOnce("headset-toasts", e, "Showing notifications in the headset failed"); }
        }

        private void Show()
        {
            GTPlayer? player = GTPlayer.Instance;
            headset = player != null ? player.mainCamera : null;
            screen = ToastFeed.ScreenMatchesHeadset && CameraManager.camera is { IsAlive: true } output ? output.Camera : null;
            IReadOnlyList<ToastEntry> entries = Toast.Feed.Entries;
            TMP_FontAsset? font = HudFonts.PlainFont;
            if (headset == null || font == null || entries.Count == 0 || !VrCameraRig.HeadsetActive)
            {
                headsetStack.Clear();
                screenStack.Clear();
                return;
            }
            float direction = CasterConfig.ToastHeadsetY.Value > 0f ? -1f : 1f;
            headsetStack.Show(Anchor(ref headsetRoot, "Headset", headset.transform, 1f), font, entries, direction);
            if (screen != null) screenStack.Show(Anchor(ref screenRoot, "Screen", screen.transform, ScreenDepthRatio), font, entries, direction);
            else screenStack.Clear();
        }

        private static Transform Anchor(ref Transform? root, string view, Transform eyes, float depthRatio)
        {
            if (root == null) root = new GameObject($"_{PluginInfo.Name} {view} Notifications").transform;
            if (root.parent != eyes)
            {
                root.SetParent(eyes, false);
                root.localRotation = Quaternion.identity;
            }
            var position = new Vector3(CasterConfig.ToastHeadsetX.Value * MetresPerCentimetre,
                CasterConfig.ToastHeadsetY.Value * MetresPerCentimetre, Distance) * depthRatio;
            if (root.localPosition != position) root.localPosition = position;
            Vector3 scale = Vector3.one * (UnitMetres * CasterConfig.ToastHeadsetScale.Value * depthRatio);
            if (root.localScale != scale) root.localScale = scale;
            return root;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            headsetStack.SetHidden(camera != headset);
            screenStack.SetHidden(camera != screen);
        }

        protected override void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            headsetStack.Dispose();
            screenStack.Dispose();
            if (headsetRoot != null) UnityEngine.Object.Destroy(headsetRoot.gameObject);
            if (screenRoot != null) UnityEngine.Object.Destroy(screenRoot.gameObject);
            base.OnDestroy();
        }
    }
}
