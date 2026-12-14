// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera.Vr;
using Zetori.Hud;

namespace Zetori.UI.Toasts.Spatial
{
    internal sealed class HeadsetToasts : ObjectComponent
    {
        private const float Distance = 0.8f;
        private const float UnitMetres = 0.0012f;
        private const float MetresPerCentimetre = 0.01f;

        private readonly SpatialToastStack stack = new SpatialToastStack(true, ToastFeed.MaximumWidth);
        private Transform? root;
        private Camera? headset;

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
            IReadOnlyList<ToastEntry> entries = Toast.Feed.Entries;
            TMP_FontAsset? font = HudFonts.PlainFont;
            if (headset == null || font == null || entries.Count == 0 || !VrCameraRig.HeadsetActive)
            {
                stack.Clear();
                return;
            }
            float direction = CasterConfig.ToastHeadsetY.Value > 0f ? -1f : 1f;
            stack.Show(Anchor(headset.transform), font, entries, direction);
        }

        private Transform Anchor(Transform head)
        {
            if (root == null) root = new GameObject($"_{PluginInfo.Name} Headset Notifications").transform;
            if (root.parent != head)
            {
                root.SetParent(head, false);
                root.localRotation = Quaternion.identity;
            }
            var position = new Vector3(CasterConfig.ToastHeadsetX.Value * MetresPerCentimetre,
                CasterConfig.ToastHeadsetY.Value * MetresPerCentimetre, Distance);
            if (root.localPosition != position) root.localPosition = position;
            Vector3 scale = Vector3.one * (UnitMetres * CasterConfig.ToastHeadsetScale.Value);
            if (root.localScale != scale) root.localScale = scale;
            return root;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera) => stack.SetHidden(camera != headset);

        protected override void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            stack.Dispose();
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
            base.OnDestroy();
        }
    }
}
