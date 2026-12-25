// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera.Vr;
using Zetori.Hud.Editing;
using Zetori.Hud.Layout;
using Zetori.Player;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.Shared;
using Photon.Pun;
using UnityEngine;

namespace Zetori.Hud.Overlays
{
    internal sealed class MiniMap : ObjectComponent
    {
        internal static new bool enabled { get => CasterConfig.MiniMapEnabled.Value; set => CasterConfig.MiniMapEnabled.Value = value; }
        internal static bool draggable { get => CasterConfig.MiniMapDraggable.Value; set => CasterConfig.MiniMapDraggable.Value = value; }
        internal static float miniMapSize { get => CasterConfig.MiniMapSize.Value; set => CasterConfig.MiniMapSize.Value = value; }
        internal static float cameraHeight { get => CasterConfig.MiniMapHeight.Value; set => CasterConfig.MiniMapHeight.Value = value; }

        private const int MinimumTextureSize = 64;
        private const int MaximumTextureSize = 2048;
        private const float EditSizeStep = 20f;
        private const float EditMinimumSize = 100f;
        private const float EditMaximumSize = 520f;
        private const float HeadsetRedrawRate = 30f;
        private const float DesktopRedrawRate = 60f;

        private readonly int windowId = Zetori.UI.Desktop.WindowIds.Next();
        private readonly Cadence headsetRedraw = new Cadence(HeadsetRedrawRate);
        private readonly Cadence desktopRedraw = new Cadence(DesktopRedrawRate);
        private static MiniMap? instance;

        private Camera? topViewCamera;
        private RenderTexture? renderTexture;

        internal static Texture? View => instance != null && instance.HasView ? instance.renderTexture : null;

        internal static void ResetPosition()
        {
            CasterConfig.MiniMapOffsetX.Value = (float)CasterConfig.MiniMapOffsetX.DefaultValue;
            CasterConfig.MiniMapOffsetY.Value = (float)CasterConfig.MiniMapOffsetY.DefaultValue;
        }

        private static bool Shown => enabled && BroadcastHud.Shows(true, HudEditor.Editing);

        private static bool Active => Shown && Target != null;

        private bool HasView => Active && renderTexture != null;

        private static Transform? Target
        {
            get
            {
                if (ReplaySession.Player is ReplayPlayer replay) return replay.Spectated?.Body;
                VRRig? selected = NetworkedPlayerManager.SelectedPlayer;
                return PhotonNetwork.InRoom && selected != null ? selected.transform : null;
            }
        }

        internal void Start()
        {
            instance = this;
            try
            {
                var cameraObject = new GameObject("_Zetori MiniMap Camera");
                DontDestroyOnLoad(cameraObject);
                topViewCamera = cameraObject.AddComponent<Camera>();
                topViewCamera.clearFlags = CameraClearFlags.Color;
                topViewCamera.backgroundColor = Color.black;
                topViewCamera.cameraType = CameraType.Reflection;
                topViewCamera.enabled = false;
            }
            catch (Exception e) { Log.Exception(e, "Creating the minimap camera failed"); }
        }

        internal void LateUpdate()
        {
            if (topViewCamera == null) return;
            Transform? target = Active ? Target : null;
            if (target == null)
            {
                topViewCamera.enabled = false;
                return;
            }
            EnsureTexture(Mathf.RoundToInt(miniMapSize * UI.UiScale.Factor));
            topViewCamera.transform.SetPositionAndRotation(target.position + Vector3.up * cameraHeight, Quaternion.Euler(90f, target.rotation.eulerAngles.y, 0f));
            topViewCamera.enabled = PictureClock.Paced || (VrCameraRig.HeadsetActive ? headsetRedraw : desktopRedraw).Due(Time.unscaledTime);
        }

        private void EnsureTexture(int size)
        {
            size = Mathf.Clamp(size, MinimumTextureSize, MaximumTextureSize);
            if (renderTexture != null && renderTexture.width == size) return;
            ReleaseTexture();
            renderTexture = new RenderTexture(size, size, 16) { name = "_Zetori MiniMap" };
            topViewCamera!.targetTexture = renderTexture;
            headsetRedraw.Reset();
            desktopRedraw.Reset();
        }

        private void ReleaseTexture()
        {
            if (renderTexture == null) return;
            if (topViewCamera != null) topViewCamera.targetTexture = null;
            renderTexture.Release();
            Destroy(renderTexture);
            renderTexture = null;
        }

        internal static void Anchor(RectTransform target)
        {
            HudPosition position = HudLayout.PositionOf(HudSlot.MiniMap);
            var corner = new Vector2(HudPositions.IsLeft(position) ? 0f : 1f, HudPositions.IsTop(position) ? 1f : 0f);
            target.anchorMin = target.anchorMax = target.pivot = corner;
            target.sizeDelta = new Vector2(miniMapSize, miniMapSize);
            target.anchoredPosition = new Vector2(
                CasterConfig.MiniMapOffsetX.Value * (corner.x > 0f ? -1f : 1f),
                CasterConfig.MiniMapOffsetY.Value * (corner.y > 0f ? -1f : 1f));
        }

        internal void OnGUI()
        {
            if (!Shown || (!HudEditor.Editing && !HasView)) return;
            Matrix4x4 previous = UI.UiScale.Begin();
            try
            {
                float size = miniMapSize;
                HudPosition position = HudLayout.PositionOf(HudSlot.MiniMap);
                bool left = HudPositions.IsLeft(position);
                bool top = HudPositions.IsTop(position);
                float x = left ? CasterConfig.MiniMapOffsetX.Value : UI.UiScale.Width - size - CasterConfig.MiniMapOffsetX.Value;
                float y = top ? CasterConfig.MiniMapOffsetY.Value : UI.UiScale.Height - size - CasterConfig.MiniMapOffsetY.Value;
                Rect rect = UI.UiScale.ClampToScreen(new Rect(x, y, size, size));
                Rect moved = UI.UiScale.ClampToScreen(GUI.Window(windowId, rect, DrawWindow, GUIContent.none, GUIStyle.none));
                if (moved.position != rect.position)
                {
                    CasterConfig.MiniMapOffsetX.Value = Mathf.Round(left ? moved.x : UI.UiScale.Width - moved.xMax);
                    CasterConfig.MiniMapOffsetY.Value = Mathf.Round(top ? moved.y : UI.UiScale.Height - moved.yMax);
                }
            }
            finally { GUI.matrix = previous; }
        }

        private void DrawWindow(int id)
        {
            if (HasView)
                GUI.DrawTexture(new Rect(0f, 0f, miniMapSize, miniMapSize), renderTexture!, ScaleMode.ScaleAndCrop, false);
            if (HudEditor.Editing) Edit();
            if (draggable || HudEditor.Editing) GUI.DragWindow();
        }

        private static void Edit()
        {
            Event current = Event.current;
            if (current.type == EventType.ScrollWheel && current.delta.y != 0f)
            {
                miniMapSize = Mathf.Clamp(Mathf.Round(miniMapSize - Mathf.Sign(current.delta.y) * EditSizeStep), EditMinimumSize, EditMaximumSize);
                current.Use();
            }
            else if (current.type == EventType.MouseDown && current.button == 1)
            {
                ResetPosition();
                miniMapSize = (float)CasterConfig.MiniMapSize.DefaultValue;
                current.Use();
            }
            HudFrame.Draw(new Rect(0f, 0f, miniMapSize, miniMapSize), "MiniMap", false);
        }

        protected override void OnDestroy()
        {
            ReleaseTexture();
            if (topViewCamera != null) Destroy(topViewCamera.gameObject);
            base.OnDestroy();
        }
    }
}
