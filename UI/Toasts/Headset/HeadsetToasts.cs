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

namespace Zetori.UI.Toasts.Headset
{
    internal sealed class HeadsetToasts : ObjectComponent
    {
        private const float Distance = 0.8f;
        private const float UnitMetres = 0.0012f;
        private const float EdgeX = 0.3f;
        private const float TopY = 0.18f;
        private const float BottomY = -0.22f;

        private readonly Dictionary<ToastEntry, HeadsetToastView> views = new Dictionary<ToastEntry, HeadsetToastView>();
        private readonly List<ToastEntry> departed = new List<ToastEntry>();
        private HeadsetToastAssets? assets;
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
                Clear();
                return;
            }
            assets ??= new HeadsetToastAssets(font);
            ToastCorner corner = CasterConfig.ToastPosition.Value;
            bool right = corner == ToastCorner.BottomRight || corner == ToastCorner.TopRight;
            bool top = corner == ToastCorner.TopRight || corner == ToastCorner.TopLeft;
            Transform anchor = Anchor(headset.transform, right, top);
            RemoveDeparted(entries);
            foreach (ToastEntry entry in entries)
            {
                entry.Hovered = false;
                if (!views.TryGetValue(entry, out HeadsetToastView view))
                {
                    view = new HeadsetToastView(anchor, assets, entry);
                    views.Add(entry, view);
                }
                view.Show(entry, right, top);
            }
        }

        private Transform Anchor(Transform head, bool right, bool top)
        {
            if (root == null)
            {
                DisposeViews();
                root = new GameObject($"_{PluginInfo.Name} Headset Notifications").transform;
            }
            if (root.parent != head)
            {
                root.SetParent(head, false);
                root.localRotation = Quaternion.identity;
            }
            var position = new Vector3(right ? EdgeX : -EdgeX, top ? TopY : BottomY, Distance);
            if (root.localPosition != position) root.localPosition = position;
            Vector3 scale = Vector3.one * (UnitMetres * CasterConfig.ToastScale.Value);
            if (root.localScale != scale) root.localScale = scale;
            return root;
        }

        private void RemoveDeparted(IReadOnlyList<ToastEntry> entries)
        {
            departed.Clear();
            foreach (ToastEntry entry in views.Keys)
                if (!Contains(entries, entry)) departed.Add(entry);
            foreach (ToastEntry entry in departed)
            {
                views[entry].Dispose();
                views.Remove(entry);
            }
        }

        private static bool Contains(IReadOnlyList<ToastEntry> entries, ToastEntry wanted)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i] == wanted) return true;
            return false;
        }

        private void Clear()
        {
            if (views.Count > 0) DisposeViews();
        }

        private void DisposeViews()
        {
            foreach (HeadsetToastView view in views.Values) view.Dispose();
            views.Clear();
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            bool hidden = camera != headset;
            foreach (HeadsetToastView view in views.Values) view.SetHidden(hidden);
        }

        protected override void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            DisposeViews();
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
            assets?.Dispose();
            assets = null;
            base.OnDestroy();
        }
    }
}
