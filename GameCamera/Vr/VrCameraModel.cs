// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.GameCamera.Feed;
using Zetori.GameCamera.Vr.Preview;
using Zetori.Shared;
using Zetori.Shared.Dynamics;
using Zetori.Shared.Vr;
using Zetori.UI.Icons;
using Zetori.UI.InGame;
using Zetori.UI.InGame.Visuals;
using Zetori.UI.Gradients;

namespace Zetori.GameCamera.Vr
{
    internal sealed class VrCameraModel : IDisposable, IGrabbable
    {
        private const string RootName = "_Zetori VR Camera";
        private const string PreviewName = "_Zetori VR Camera Preview";
        private const string TextureKeyword = "_USE_TEXTURE";
        private const int PreviewWidth = 640;
        private const int PreviewHeight = 360;
        private const int PreviewDepthBits = 16;
        private const float PreviewRange = 6f;
        private const float PreviewRate = 30f;
        private const float BarOffset = 0.262f;
        private const float BarHalfLength = 0.105f;
        private const float PreviewBarHalfWidth = 0.022f;
        private const float GrabReach = 0.11f;
        private const float ModeColumn = 0.16225f;
        private const float FirstModeRow = 0.09455f;
        private const float ThirdModeRow = 0.04885f;
        private const float FollowModeRow = 0.00315f;
        private const float HandModeRow = -0.04255f;
        private const float ActionRow = -0.116f;
        private const float FlipColumn = -0.1558f;
        private const float CosmeticsColumn = -0.0519f;
        private const float RollLockColumn = 0.0519f;
        private const float SmoothingColumn = 0.1558f;
        private const float SaveSpotColumn = 0.018f;
        private const float FieldOfViewDownColumn = 0.090f;
        private const float FieldOfViewUpColumn = 0.191f;
        private const float TintThreshold = 0.01f;
        private const float ButtonGlowMix = 0.55f;
        private const float ScreenBlinkRate = 9f;

        private static readonly Vector2 ScreenCenter = new Vector2(-0.046f, 0.026f);
        private static readonly Vector2 ScreenSize = new Vector2(0.32f, 0.18f);
        private static readonly Vector3 RearLensPosition = new Vector3(-0.046f, 0.026f, 0.014f);
        private static readonly Vector3 ScreenLensPosition = new Vector3(-0.046f, 0.026f, -0.016f);
        private static readonly Quaternion ScreenLensRotation = Quaternion.Euler(0f, 180f, 0f);
        private static readonly Color ScreenBlinkColor = new Color(0.2f, 0.2f, 0.2f);
        private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapProperty = Shader.PropertyToID("_BaseMap");

        private readonly List<VrCameraButton> buttons = new List<VrCameraButton>();
        private readonly MaterialPropertyBlock tintBlock = new MaterialPropertyBlock();
        private readonly InGameModel shell;
        private readonly GameObject previewObject;
        private readonly Camera previewCamera;
        private readonly RenderTexture previewTexture;
        private readonly Cadence previewCadence = new Cadence(PreviewRate);
        private VrCameraTile[] modeTiles = Array.Empty<VrCameraTile>();
        private VrCameraTile saveSpotTile = null!;
        private VrCameraTile fieldOfViewDownTile = null!;
        private VrCameraTile fieldOfViewUpTile = null!;
        private VrCameraTile flipTile = null!;
        private VrCameraTile cosmeticsTile = null!;
        private VrCameraTile rollLockTile = null!;
        private VrCameraTile smoothingTile = null!;
        private VrCameraFace face = null!;
        private VrCameraToasts toasts = null!;
        private Renderer screenRenderer = null!;
        private Color accent = UI.ColorSpace.Current.Color;
        private bool cosmeticsOn;
        private bool rollLockOn;
        private bool smoothingOn;
        private VrCameraMode? shownMode;
        private bool lensFlipped;
        private bool screenHidden;
        private bool screenTinted;
        private Spring screenPunch = default;
        private float screenBlink;

        public Transform Root => shell.Root;
        internal Transform Lens { get; private set; } = null!;
        internal VrCameraButton[] ModeButtons { get; private set; } = Array.Empty<VrCameraButton>();
        internal VrCameraButton SaveSpotButton => saveSpotTile.Button;
        internal VrCameraButton FieldOfViewDown => fieldOfViewDownTile.Button;
        internal VrCameraButton FieldOfViewUp => fieldOfViewUpTile.Button;
        internal VrCameraButton FlipButton => flipTile.Button;
        internal VrCameraButton CosmeticsButton => cosmeticsTile.Button;
        internal VrCameraButton RollLockButton => rollLockTile.Button;
        internal VrCameraButton SmoothingButton => smoothingTile.Button;

        private VrCameraModel(Camera source, InGameModel shell)
        {
            this.shell = shell;
            previewObject = new GameObject(PreviewName);
            UnityEngine.Object.DontDestroyOnLoad(previewObject);
            previewTexture = new RenderTexture(PreviewWidth, PreviewHeight, PreviewDepthBits) { name = PreviewName };
            previewCamera = previewObject.AddComponent<Camera>();
            previewCamera.CopyFrom(source);
            previewCamera.stereoTargetEye = StereoTargetEyeMask.None;
            previewCamera.targetTexture = previewTexture;
            previewCamera.enabled = false;
        }

        internal static VrCameraModel Create(Camera source)
        {
            var model = new VrCameraModel(source, InGameModel.Create(RootName));
            try
            {
                model.Build();
                RenderPipelineManager.beginCameraRendering += model.OnBeginCameraRendering;
                return model;
            }
            catch
            {
                model.Dispose();
                throw;
            }
        }

        internal void SetScale(float scale, Vector2 deformation) => shell.SetScale(scale, deformation);

        internal void Show() => shell.Show();

        internal void Hide()
        {
            shell.Hide();
            previewCamera.enabled = false;
        }

        internal void WarmPreview(Transform view)
        {
            shell.Hide();
            previewCamera.transform.SetPositionAndRotation(view.position, view.rotation);
            previewCamera.enabled = true;
        }

        internal Pose LensPose(float scale) =>
            new Pose(Root.position + Root.rotation * (Lens.localPosition * scale), Root.rotation * Lens.localRotation);

        internal void OfferToPreview()
        {
            var face = new Vector2(InGameMetrics.FaceHalfWidth, InGameMetrics.FaceHalfHeight);
            var bar = new Vector2(PreviewBarHalfWidth, BarHalfLength);
            VrPreview.Offer(PreviewTarget.On(Root, new Vector3(0f, 0f, InGameMetrics.FaceDepth), face));
            VrPreview.Offer(PreviewTarget.On(Root, new Vector3(-BarOffset, 0f, 0f), bar, true));
            VrPreview.Offer(PreviewTarget.On(Root, new Vector3(BarOffset, 0f, 0f), bar, true));
        }

        public bool WithinGrabReach(Vector3 hand)
        {
            Vector3 local = Root.InverseTransformPoint(hand);
            float across = Mathf.Abs(local.x) - BarOffset;
            float along = Mathf.Max(0f, Mathf.Abs(local.y) - BarHalfLength);
            return across * across + along * along + local.z * local.z <= GrabReach * GrabReach;
        }

        internal void SetMode(VrCameraMode mode)
        {
            if (shownMode == mode) return;
            bool modeChanged = shownMode != null;
            shownMode = mode;
            Repaint();
            ApplyLens();
            if (!modeChanged) return;
            ModeButtons[(int)mode].Flash();
            BlinkScreen();
        }

        internal void SetAccent(Color32 themeAccent)
        {
            if (!shell.Shown) return;
            accent = themeAccent;
            if (PanelGradient.Active) shell.SetRimGradient();
            else shell.SetAccent(themeAccent);
            Repaint();
        }

        internal void SetSwitches(bool cosmetics, bool rollLock, bool smoothing)
        {
            cosmeticsOn = cosmetics;
            rollLockOn = rollLock;
            smoothingOn = smoothing;
        }

        internal void ShowFieldOfView(float fieldOfView) => face.ShowFieldOfView(fieldOfView);

        internal void FlipLens()
        {
            lensFlipped = !lensFlipped;
            ApplyLens();
            BlinkScreen();
            FlipButton.Flash();
        }

        internal void BlinkScreen() => screenBlink = 1f;

        internal void PunchScreen(float direction) => VrCameraScreenPunch.Kick(ref screenPunch, direction);

        internal void RelaxButtons(float deltaTime)
        {
            for (int i = 0; i < buttons.Count; i++) buttons[i].Relax(deltaTime);
        }

        internal void UpdateEffects(float deltaTime)
        {
            for (int i = 0; i < buttons.Count; i++) ApplyButtonGlow(buttons[i]);
            VrCameraScreenPunch.Step(ref screenPunch, deltaTime);
            ApplyScreenShape();
            screenBlink = Easing.Approach(screenBlink, 0f, ScreenBlinkRate, deltaTime);
            ApplyScreenBlink();
            if (shell.Shown) toasts.Show();
            else toasts.Clear();
        }

        private void Repaint()
        {
            bool firstPerson = shownMode == VrCameraMode.FirstPerson;
            for (int i = 0; i < modeTiles.Length; i++) modeTiles[i].Paint(shownMode == (VrCameraMode)i, true, accent);
            flipTile.Paint(false, shownMode == VrCameraMode.Handheld, accent);
            cosmeticsTile.Paint(cosmeticsOn, firstPerson, accent);
            rollLockTile.Paint(rollLockOn, firstPerson, accent);
            smoothingTile.Paint(smoothingOn, firstPerson, accent);
            saveSpotTile.Paint(false, true, accent);
            fieldOfViewDownTile.Paint(false, true, accent);
            fieldOfViewUpTile.Paint(false, true, accent);
            face.Paint(accent);
        }

        private void ApplyButtonGlow(VrCameraButton button)
        {
            Renderer renderer = button.Renderer;
            if (button.Glow > TintThreshold)
            {
                Color color = renderer.sharedMaterial.GetColor(BaseColorProperty);
                Color tinted = Color.Lerp(color, Color.white, button.Glow * ButtonGlowMix);
                tinted.a = color.a;
                tintBlock.SetColor(BaseColorProperty, tinted);
                renderer.SetPropertyBlock(tintBlock);
                button.Tinted = true;
            }
            else if (button.Tinted)
            {
                renderer.SetPropertyBlock(null);
                button.Tinted = false;
            }
        }

        private void ApplyScreenBlink()
        {
            if (screenBlink <= TintThreshold)
            {
                screenBlink = 0f;
                if (!screenTinted) return;
                screenRenderer.SetPropertyBlock(null);
                screenTinted = false;
                return;
            }
            tintBlock.SetColor(BaseColorProperty, Color.Lerp(Color.white, ScreenBlinkColor, screenBlink));
            screenRenderer.SetPropertyBlock(tintBlock);
            screenTinted = true;
        }

        private void ApplyScreenShape()
        {
            float punch = VrCameraScreenPunch.Scale(screenPunch);
            var scale = new Vector3(ScreenSize.x * punch, ScreenSize.y * punch, 1f);
            Transform screen = screenRenderer.transform;
            if (!screen.localScale.Equals(scale)) screen.localScale = scale;
        }

        private void ApplyLens()
        {
            bool facesScreenSide = lensFlipped && shownMode == VrCameraMode.Handheld;
            Lens.localPosition = facesScreenSide ? ScreenLensPosition : RearLensPosition;
            Lens.localRotation = facesScreenSide ? ScreenLensRotation : Quaternion.identity;
        }

        internal void UpdatePreview(Vector3 position, Quaternion rotation, float fieldOfView, int cullingMask, float viewerDistance, float scale)
        {
            previewCamera.transform.SetPositionAndRotation(position, rotation);
            previewCamera.fieldOfView = fieldOfView;
            previewCamera.cullingMask = cullingMask;
            previewCamera.enabled = viewerDistance <= PreviewRange * scale && previewCadence.Due(Time.unscaledTime);
        }

        private void Build()
        {
            shell.Show();
            var screenPosition = new Vector3(ScreenCenter.x, ScreenCenter.y, InGameMetrics.QuadDepth);
            screenRenderer = SurfaceDrawing.Quad(shell, "screen", Root, screenPosition, ScreenSize, CreateScreenMaterial());

            modeTiles = new[]
            {
                Pressable(VrCameraTile.Mode(shell, IconGlyph.Person, "FIRST", new Vector2(ModeColumn, FirstModeRow))),
                Pressable(VrCameraTile.Mode(shell, IconGlyph.People, "THIRD", new Vector2(ModeColumn, ThirdModeRow))),
                Pressable(VrCameraTile.Mode(shell, IconGlyph.Move, "FOLLOW", new Vector2(ModeColumn, FollowModeRow))),
                Pressable(VrCameraTile.Mode(shell, IconGlyph.Camcorder, "HAND", new Vector2(ModeColumn, HandModeRow)))
            };
            ModeButtons = Array.ConvertAll(modeTiles, tile => tile.Button);
            saveSpotTile = Pressable(VrCameraTile.SaveSpot(shell, new Vector2(SaveSpotColumn, VrCameraFace.HeaderRow)));
            fieldOfViewDownTile = Pressable(VrCameraTile.Step(shell, "-", new Vector2(FieldOfViewDownColumn, VrCameraFace.HeaderRow)));
            fieldOfViewUpTile = Pressable(VrCameraTile.Step(shell, "+", new Vector2(FieldOfViewUpColumn, VrCameraFace.HeaderRow)));
            flipTile = Pressable(VrCameraTile.Action(shell, IconGlyph.Flip, "FLIP", new Vector2(FlipColumn, ActionRow)));
            cosmeticsTile = Pressable(VrCameraTile.Action(shell, IconGlyph.Sparkles, "COSMETICS", new Vector2(CosmeticsColumn, ActionRow)));
            rollLockTile = Pressable(VrCameraTile.Action(shell, IconGlyph.Level, "ROLL LOCK", new Vector2(RollLockColumn, ActionRow)));
            smoothingTile = Pressable(VrCameraTile.Action(shell, IconGlyph.Smooth, "SMOOTH", new Vector2(SmoothingColumn, ActionRow)));
            face = new VrCameraFace(shell);
            toasts = new VrCameraToasts(Root, ScreenCenter, ScreenSize);

            var lens = new GameObject("lens");
            lens.transform.SetParent(Root, false);
            Lens = lens.transform;
            ApplyLens();
        }

        private VrCameraTile Pressable(VrCameraTile tile)
        {
            buttons.Add(tile.Button);
            return tile;
        }

        private Material CreateScreenMaterial()
        {
            Material material = shell.CreateMaterial(Color.white);
            material.EnableKeyword(TextureKeyword);
            material.SetTexture(BaseMapProperty, previewTexture);
            return material;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            shell.SetHiddenFromView(CameraFeed.Films(camera));
            bool hidden = camera == previewCamera;
            toasts.SetHidden(hidden);
            if (hidden == screenHidden) return;
            screenHidden = hidden;
            if (screenRenderer != null) screenRenderer.forceRenderingOff = hidden;
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            if (previewCamera != null) previewCamera.targetTexture = null;
            if (previewTexture != null)
            {
                previewTexture.Release();
                UnityEngine.Object.Destroy(previewTexture);
            }
            if (previewObject != null) UnityEngine.Object.Destroy(previewObject);
            toasts?.Dispose();
            shell.Dispose();
        }
    }
}
