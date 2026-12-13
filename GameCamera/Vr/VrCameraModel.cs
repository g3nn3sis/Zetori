// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Base.Remote;
using Zetori.Hud;
using Zetori.Shared;
using Zetori.Shared.Assets;
using Zetori.Shared.Dynamics;
using Zetori.Shared.Vr;

namespace Zetori.GameCamera.Vr
{
    internal sealed class VrCameraModel : IDisposable, IGrabbable
    {
        private const string ModelName = "VR Camera";
        private const string MeshResource = "Zetori.Models.vr_camera.zmdl";
        private const string TextureResource = "Zetori.Models.vr_camera.png";
        private const string TextureKeyword = "_USE_TEXTURE";
        private const float GradientPhaseStep = 0.01f;
        private const int PreviewWidth = 640;
        private const int PreviewHeight = 360;
        private const int PreviewDepthBits = 16;
        private const float PreviewRange = 6f;
        private const float PreviewRate = 30f;
        private const float LabelFontSize = 0.09f;
        private const float MinimumLabelFontSize = 0.04f;
        private const int LabelSortingOrder = 1;
        private const float BarOffset = 0.247f;
        private const float BarHalfLength = 0.1075f;
        private const float GrabReach = 0.11f;
        private const float BottomRowHeight = -0.1f;
        private const float BottomRowDepth = -0.0165f;
        private const float FieldOfViewDownAcross = -0.1575f;
        private const float FieldOfViewUpAcross = -0.0945f;
        private const float FlipAcross = -0.0315f;
        private const float CosmeticsAcross = 0.0315f;
        private const float RollLockAcross = 0.0945f;
        private const float SmoothingAcross = 0.1575f;
        private const string FieldOfViewDownPart = "button_fovdown";
        private const string FieldOfViewUpPart = "button_fovup";
        private const string FlipPart = "button_flip";
        private const string FlipIconPart = "flip_icon";
        private const string FlipDotPart = "flip_dot";
        private const string CosmeticsPart = "button_cosmetics";
        private const string RollLockPart = "button_rolllock";
        private const string SmoothingPart = "button_smooth";
        private const float TintThreshold = 0.01f;
        private const float ButtonGlowMix = 0.55f;
        private const float ScreenBlinkRate = 9f;

        private static readonly string[] ModeButtonParts = { "button_first", "button_third", "button_follow", "button_hand" };
        private static readonly Vector3 RearLensPosition = new Vector3(-0.028f, 0.022f, 0.014f);
        private static readonly Vector3 ScreenLensPosition = new Vector3(-0.028f, 0.022f, -0.016f);
        private static readonly Quaternion ScreenLensRotation = Quaternion.Euler(0f, 180f, 0f);
        private static readonly Vector3 LabelOffset = new Vector3(0f, 0f, -0.0034f);
        private static readonly Vector2 LabelSize = new Vector2(0.05f, 0.03f);
        private static readonly Color ButtonColor = new Color(0.2f, 0.22f, 0.26f);
        private static readonly Color FlipUnavailableColor = new Color(0.38f, 0.4f, 0.44f);
        private static readonly Color ScreenBlinkColor = new Color(0.2f, 0.2f, 0.2f);
        private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapProperty = Shader.PropertyToID("_BaseMap");

        private readonly List<Material> materials = new List<Material>();
        private readonly List<Material> activeMaterials = new List<Material>();
        private readonly List<Vector2> activePositions = new List<Vector2>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<VrCameraButton> buttons = new List<VrCameraButton>();
        private readonly List<TextMeshPro> switchLabels = new List<TextMeshPro>();
        private readonly MaterialPropertyBlock tintBlock = new MaterialPropertyBlock();
        private readonly GameObject root;
        private readonly GameObject previewObject;
        private readonly Camera previewCamera;
        private readonly RenderTexture previewTexture;
        private readonly Cadence previewCadence = new Cadence(PreviewRate);
        private Texture2D? bodyTexture;
        private VrCameraBodyTint bodyTint = null!;
        private Color32? shownAccent;
        private bool? shownGradient;
        private int shownGradientVersion;
        private UI.Gradients.GradientDirection shownGradientDirection;
        private bool shownGradientAnimated;
        private float shownGradientPhase;
        private Renderer screenRenderer = null!;
        private Material idleButton = null!;
        private Material cosmeticsActive = null!;
        private Material rollLockActive = null!;
        private Material smoothingActive = null!;
        private Renderer flipIcon = null!;
        private Material flipAvailable = null!;
        private Material flipUnavailable = null!;
        private VrCameraMode? shownMode;
        private bool lensFlipped;
        private bool screenHidden;
        private bool screenTinted;
        private Spring screenPunch = default;
        private Vector3 screenRestPosition;
        private Vector3 screenCenter;
        private float screenBlink;

        public Transform Root => root.transform;
        internal Transform Lens { get; private set; } = null!;
        internal VrCameraButton[] ModeButtons { get; private set; } = Array.Empty<VrCameraButton>();
        internal VrCameraButton FieldOfViewDown { get; private set; } = null!;
        internal VrCameraButton FieldOfViewUp { get; private set; } = null!;
        internal VrCameraButton FlipButton { get; private set; } = null!;
        internal VrCameraButton CosmeticsButton { get; private set; } = null!;
        internal VrCameraButton RollLockButton { get; private set; } = null!;
        internal VrCameraButton SmoothingButton { get; private set; } = null!;

        private VrCameraModel(Camera source)
        {
            root = new GameObject("_Zetori VR Camera");
            UnityEngine.Object.DontDestroyOnLoad(root);
            previewObject = new GameObject("_Zetori VR Camera Preview");
            UnityEngine.Object.DontDestroyOnLoad(previewObject);
            previewTexture = new RenderTexture(PreviewWidth, PreviewHeight, PreviewDepthBits) { name = "_Zetori VR Camera Preview" };
            previewCamera = previewObject.AddComponent<Camera>();
            previewCamera.CopyFrom(source);
            previewCamera.cameraType = CameraType.Reflection;
            previewCamera.stereoTargetEye = StereoTargetEyeMask.None;
            previewCamera.targetTexture = previewTexture;
            previewCamera.enabled = false;
        }

        internal static VrCameraModel Create(Camera source)
        {
            var model = new VrCameraModel(source);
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

        internal void SetScale(float scale, Vector2 deformation)
        {
            Vector3 size = new Vector3(scale * deformation.x, scale * deformation.y, scale);
            if (!root.transform.localScale.Equals(size)) root.transform.localScale = size;
        }

        internal void Show()
        {
            if (!root.activeSelf) root.SetActive(true);
        }

        internal void Hide()
        {
            if (root.activeSelf) root.SetActive(false);
            previewCamera.enabled = false;
        }

        internal Pose LensPose(float scale) =>
            new Pose(root.transform.position + root.transform.rotation * (Lens.localPosition * scale), root.transform.rotation * Lens.localRotation);

        public bool WithinGrabReach(Vector3 hand)
        {
            Vector3 local = root.transform.InverseTransformPoint(hand);
            float across = Mathf.Abs(local.x) - BarOffset;
            float along = Mathf.Max(0f, Mathf.Abs(local.y) - BarHalfLength);
            return across * across + along * along + local.z * local.z <= GrabReach * GrabReach;
        }

        internal void SetMode(VrCameraMode mode)
        {
            if (shownMode == mode) return;
            bool modeChanged = shownMode != null;
            shownMode = mode;
            for (int i = 0; i < ModeButtons.Length; i++)
                ModeButtons[i].Renderer.sharedMaterial = i == (int)mode ? activeMaterials[i] : idleButton;
            flipIcon.sharedMaterial = mode == VrCameraMode.Handheld ? flipAvailable : flipUnavailable;
            ApplyLens();
            ApplySwitchLabels();
            if (!modeChanged) return;
            ModeButtons[(int)mode].Flash();
            BlinkScreen();
        }

        internal void SetAccent(Color32 accent)
        {
            if (!root.activeSelf) return;
            bool gradient = UI.Gradients.PanelGradient.Active;
            UI.Gradients.GradientDirection direction = UI.Gradients.PanelGradient.Direction;
            int version = UI.Gradients.PanelGradient.Version;
            bool animated = UI.Gradients.PanelGradient.Animated;
            float phase = UI.Gradients.PanelGradient.Phase;
            if (gradient)
            {
                if (shownGradient == true && shownGradientVersion == version && shownGradientDirection == direction && GradientPhaseUnchanged(animated, phase)) return;
                shownGradientVersion = version;
                shownGradientDirection = direction;
                shownGradientAnimated = animated;
                shownGradientPhase = phase;
            }
            else
            {
                if (shownGradient == false && shownAccent is Color32 shown && shown.r == accent.r && shown.g == accent.g && shown.b == accent.b) return;
                shownAccent = accent;
            }
            shownGradient = gradient;
            for (int i = 0; i < activeMaterials.Count; i++)
                SetMaterialColor(activeMaterials[i], gradient ? UI.Gradients.PanelGradient.SampleAt(activePositions[i].x, activePositions[i].y) : (Color)accent);
            if (gradient) bodyTint.ApplyGradient();
            else bodyTint.Apply(accent);
        }

        private bool GradientPhaseUnchanged(bool animated, float phase) =>
            animated == shownGradientAnimated && (!animated || Mathf.Abs(phase - shownGradientPhase) < GradientPhaseStep);

        private static void SetMaterialColor(Material material, Color color)
        {
            color.a = 1f;
            material.SetColor(BaseColorProperty, color);
        }

        internal void SetSwitches(bool cosmetics, bool rollLock, bool smoothing)
        {
            ShowSwitch(CosmeticsButton, cosmeticsActive, cosmetics);
            ShowSwitch(RollLockButton, rollLockActive, rollLock);
            ShowSwitch(SmoothingButton, smoothingActive, smoothing);
        }

        private void ShowSwitch(VrCameraButton button, Material activeMaterial, bool on)
        {
            Material material = on ? activeMaterial : idleButton;
            if (button.Renderer.sharedMaterial != material) button.Renderer.sharedMaterial = material;
        }

        private void ApplySwitchLabels()
        {
            Color color = shownMode == VrCameraMode.FirstPerson ? Color.white : FlipUnavailableColor;
            foreach (TextMeshPro label in switchLabels) label.color = color;
        }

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
            var scale = new Vector3(punch, punch, 1f);
            Transform screen = screenRenderer.transform;
            if (screen.localScale.Equals(scale)) return;
            screen.localScale = scale;
            screen.localPosition = screenRestPosition + Vector3.Scale(Vector3.one - scale, screenCenter);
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
            byte[] meshData = RemoteAssets.Read(MeshResource) ?? throw new FileNotFoundException("The VR camera model is missing.", MeshResource);
            Dictionary<string, ModelPart> parts = ModelFile.Read(meshData, ModelName);
            foreach (ModelPart part in parts.Values) meshes.Add(part.Mesh);
            ArrangeBottomRow(parts);
            bodyTexture = AssetManager.LoadTexture(TextureResource, true) ?? throw new FileNotFoundException("The VR camera texture is missing.", TextureResource);

            var projection = new VrCameraProjection(parts["body"], parts["screen"]);
            bodyTint = new VrCameraBodyTint(bodyTexture, parts["body"], projection);
            idleButton = CreateMaterial(ButtonColor);
            foreach (string partName in ModeButtonParts) AddActiveMaterial(parts[partName], projection);
            cosmeticsActive = AddActiveMaterial(parts[CosmeticsPart], projection);
            rollLockActive = AddActiveMaterial(parts[RollLockPart], projection);
            smoothingActive = AddActiveMaterial(parts[SmoothingPart], projection);
            Place(parts["body"], "body", CreateTexturedMaterial(bodyTexture), root.transform);
            ModelPart screenPart = parts["screen"];
            screenRenderer = Place(screenPart, "screen", CreateTexturedMaterial(previewTexture), root.transform);
            screenRestPosition = screenPart.Pivot;
            screenCenter = screenPart.Mesh.bounds.center;

            ModeButtons = new[]
            {
                Button(parts, "button_first", "FIRST"),
                Button(parts, "button_third", "THIRD"),
                Button(parts, "button_follow", "FOLLOW"),
                Button(parts, "button_hand", "HAND")
            };
            FieldOfViewDown = Button(parts, FieldOfViewDownPart, "FOV -");
            FieldOfViewUp = Button(parts, FieldOfViewUpPart, "FOV +");
            CosmeticsButton = SwitchButton(parts, CosmeticsPart, "COSMETICS");
            RollLockButton = SwitchButton(parts, RollLockPart, "ROLL LOCK");
            SmoothingButton = SwitchButton(parts, SmoothingPart, "SMOOTH");

            var lens = new GameObject("lens");
            lens.transform.SetParent(root.transform, false);
            Lens = lens.transform;
            ApplyLens();
            BuildFlipButton(parts);

            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        private static void ArrangeBottomRow(Dictionary<string, ModelPart> parts)
        {
            Mesh capMesh = parts[FieldOfViewDownPart].Mesh;
            Vector3 flipShift = Vector3.right * (FlipAcross - parts[FlipPart].Pivot.x);
            Shift(parts, FlipIconPart, flipShift);
            Shift(parts, FlipDotPart, flipShift);
            parts[FieldOfViewDownPart] = BottomRowPart(FieldOfViewDownAcross, capMesh);
            parts[FieldOfViewUpPart] = BottomRowPart(FieldOfViewUpAcross, parts[FieldOfViewUpPart].Mesh);
            parts[FlipPart] = BottomRowPart(FlipAcross, parts[FlipPart].Mesh);
            parts[CosmeticsPart] = BottomRowPart(CosmeticsAcross, parts[CosmeticsPart].Mesh);
            parts[RollLockPart] = BottomRowPart(RollLockAcross, capMesh);
            parts[SmoothingPart] = BottomRowPart(SmoothingAcross, capMesh);
        }

        private static ModelPart BottomRowPart(float across, Mesh mesh) =>
            new ModelPart(new Vector3(across, BottomRowHeight, BottomRowDepth), mesh);

        private static void Shift(Dictionary<string, ModelPart> parts, string partName, Vector3 offset)
        {
            ModelPart part = parts[partName];
            parts[partName] = new ModelPart(part.Pivot + offset, part.Mesh);
        }

        private void BuildFlipButton(Dictionary<string, ModelPart> parts)
        {
            flipAvailable = CreateMaterial(Color.white);
            flipUnavailable = CreateMaterial(FlipUnavailableColor);
            MeshRenderer cap = Place(parts[FlipPart], FlipPart, idleButton, root.transform);
            flipIcon = Place(parts[FlipIconPart], "icon", flipAvailable, root.transform);
            flipIcon.transform.SetParent(cap.transform, true);
            Material iconLens = CreateMaterial(ButtonColor);
            Place(parts[FlipDotPart], "lens", iconLens, root.transform).transform.SetParent(cap.transform, true);
            FlipButton = new VrCameraButton(cap.transform, cap);
            buttons.Add(FlipButton);
        }

        private Material AddActiveMaterial(ModelPart part, VrCameraProjection projection)
        {
            Material material = CreateMaterial(UI.ColorSpace.Current.Color);
            activeMaterials.Add(material);
            activePositions.Add(projection.Position(part));
            return material;
        }

        private VrCameraButton Button(Dictionary<string, ModelPart> parts, string partName, string label)
        {
            MeshRenderer renderer = Place(parts[partName], partName, idleButton, root.transform);
            Text("label", renderer.transform, LabelOffset, LabelSize, LabelFontSize, TextAlignmentOptions.Center).text = label;
            var button = new VrCameraButton(renderer.transform, renderer);
            buttons.Add(button);
            return button;
        }

        private VrCameraButton SwitchButton(Dictionary<string, ModelPart> parts, string partName, string label)
        {
            VrCameraButton button = Button(parts, partName, label);
            TextMeshPro text = button.Renderer.GetComponentInChildren<TextMeshPro>();
            text.enableAutoSizing = true;
            text.fontSizeMin = MinimumLabelFontSize;
            text.fontSizeMax = LabelFontSize;
            switchLabels.Add(text);
            return button;
        }

        private static MeshRenderer Place(ModelPart part, string name, Material material, Transform parent)
        {
            var partObject = new GameObject(name);
            partObject.transform.SetParent(parent, false);
            partObject.transform.localPosition = part.Pivot;
            partObject.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            var renderer = partObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private TextMeshPro Text(string name, Transform parent, Vector3 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
        {
            var textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);
            textObject.transform.localPosition = position;
            var text = textObject.AddComponent<TextMeshPro>();
            text.rectTransform.sizeDelta = size;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = Color.white;
            text.sortingOrder = LabelSortingOrder;
            TMP_FontAsset? font = HudFonts.VrPanelFont;
            if (font != null) text.font = font;
            return text;
        }

        private Material CreateTexturedMaterial(Texture texture)
        {
            Material material = CreateMaterial(Color.white);
            material.EnableKeyword(TextureKeyword);
            material.SetTexture(BaseMapProperty, texture);
            return material;
        }

        private Material CreateMaterial(Color color)
        {
            var material = new Material(UberShader.ReferenceMaterial);
            material.SetColor(BaseColorProperty, color);
            materials.Add(material);
            return material;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            bool hidden = camera == previewCamera;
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
            bodyTint?.Dispose();
            if (bodyTexture != null) UnityEngine.Object.Destroy(bodyTexture);
            foreach (Material material in materials)
                if (material != null) UnityEngine.Object.Destroy(material);
            materials.Clear();
            foreach (Mesh mesh in meshes)
                if (mesh != null) UnityEngine.Object.Destroy(mesh);
            meshes.Clear();
            if (previewObject != null) UnityEngine.Object.Destroy(previewObject);
            if (root != null) UnityEngine.Object.Destroy(root);
        }
    }
}
