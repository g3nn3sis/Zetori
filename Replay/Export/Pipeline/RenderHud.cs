// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Zetori.Hud;
using Zetori.Hud.Overlays;

namespace Zetori.Replay.Export.Pipeline
{
    internal sealed class RenderHud : IDisposable
    {
        private const float Remote = -5000f;
        private const float PlaneDistance = 10f;
        private const float FarPlane = 20f;
        private const float HalfHeight = 5f;
        private const int MinimapSortingOrder = 0;

        private readonly RenderJob job;
        private readonly List<Canvas> moved = new List<Canvas>();
        private Camera? hudCamera;
        private Camera? baseCamera;
        private GameObject? minimap;
        private RawImage? minimapImage;

        internal RenderHud(RenderJob job) => this.job = job;

        internal void Attach(Camera view)
        {
            Camera target = Stack(view);
            IReadOnlyList<HudOverlay> overlays = HudOverlay.Live;
            for (int i = 0; i < overlays.Count; i++)
                if (job.Includes(OptionFor(overlays[i])))
                    Move(overlays[i].Canvas, target);
            if (job.Includes(RenderOptions.Minimap)) Minimap(target);
        }

        public void Dispose()
        {
            foreach (Canvas canvas in moved)
            {
                if (canvas == null) continue;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
            }
            moved.Clear();
            if (minimap != null) UnityEngine.Object.Destroy(minimap);
            if (baseCamera != null && hudCamera != null) baseCamera.GetUniversalAdditionalCameraData().cameraStack?.Remove(hudCamera);
            if (hudCamera != null) UnityEngine.Object.Destroy(hudCamera.gameObject);
            hudCamera = null;
            baseCamera = null;
        }

        private Camera Stack(Camera view)
        {
            if (hudCamera != null) return hudCamera;
            List<Camera>? stack = view.GetUniversalAdditionalCameraData().cameraStack;
            if (stack == null) return view;
            var holder = new GameObject("_Zetori Render HUD");
            UnityEngine.Object.DontDestroyOnLoad(holder);
            holder.transform.position = new Vector3(0f, Remote, 0f);
            hudCamera = holder.AddComponent<Camera>();
            hudCamera.orthographic = true;
            hudCamera.orthographicSize = HalfHeight;
            hudCamera.farClipPlane = FarPlane;
            hudCamera.targetTexture = view.targetTexture;
            UniversalAdditionalCameraData data = hudCamera.GetUniversalAdditionalCameraData();
            data.renderType = CameraRenderType.Overlay;
            data.renderPostProcessing = false;
            data.allowXRRendering = false;
            stack.Add(hudCamera);
            baseCamera = view;
            return hudCamera;
        }

        private void Move(Canvas? canvas, Camera target)
        {
            if (canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay) return;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = target;
            canvas.planeDistance = target == hudCamera ? PlaneDistance : target.nearClipPlane * 2f;
            moved.Add(canvas);
        }

        private void Minimap(Camera target)
        {
            Texture? view = MiniMap.View;
            if (minimap == null)
            {
                if (view == null) return;
                RectTransform root = HudCanvas.Create("_Zetori Render MiniMap", MinimapSortingOrder);
                minimap = root.gameObject;
                minimapImage = HudBuild.Child(root, "View").gameObject.AddComponent<RawImage>();
                minimapImage.raycastTarget = false;
                Move(root.GetComponent<Canvas>(), target);
            }
            minimapImage!.texture = view;
            minimapImage.enabled = view != null;
            MiniMap.Anchor(minimapImage.rectTransform);
        }

        private static RenderOptions OptionFor(HudOverlay overlay) => overlay switch
        {
            Scoreboard => RenderOptions.Scoreboard,
            KillFeed => RenderOptions.BroadcastGraphics,
            _ => RenderOptions.Hud
        };
    }
}
