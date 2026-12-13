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
        private const string DepthPass = "DepthOnly";
        private const string RenderTypeTag = "RenderType";
        private const string TransparentRenderType = "Transparent";
        private const int ScreenDrawOrder = 1;
        private const int ButtonDrawOrder = 2;
        private const int IconDrawOrder = 3;
        private const int IconLensDrawOrder = 4;
        private const int LabelSortingOrder = 1;
        private const float BarOffset = 0.247f;
        private const float BarHalfLength = 0.1075f;
        private const float GrabReach = 0.11f;
        private const string CosmeticsPart = "button_cosmetics";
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
        private static readonly int SourceBlendProperty = Shader.PropertyToID("_SrcBlend");
        private static readonly int DestinationBlendProperty = Shader.PropertyToID("_DstBlend");
        private static readonly int SourceAlphaBlendProperty = Shader.PropertyToID("_SrcBlendAlpha");
        private static readonly int DestinationAlphaBlendProperty = Shader.PropertyToID("_DstBlendAlpha");
        private static readonly int DepthWriteProperty = Shader.PropertyToID("_ZWrite");

        private readonly List<Material> materials = new List<Material>();
        private readonly List<Color> materialColors = new List<Color>();
        private readonly List<Material> activeMaterials = new List<Material>();
        private readonly List<Vector2> activePositions = new List<Vector2>();
        private readonly List<int> materialDrawOrders = new List<int>();
        private readonly List<TextMeshPro> labels = new List<TextMeshPro>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<VrCameraButton> buttons = new List<VrCameraButton>();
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
        private Renderer flipIcon = null!;
        private Material flipAvailable = null!;
        private Material flipUnavailable = null!;
        private TextMeshPro cosmeticsLabel = null!;
        private VrCameraMode? shownMode;
        private bool? shownCosmetics;
        private bool lensFlipped;
        private bool screenHidden;
        private bool blending;
        private bool screenTinted;
        private Spring screenPunch = default;
        private Vector3 screenRestPosition;
        private Vector3 screenCenter;
        private float screenPower = 1f;
        private float screenBlink;
        private float shownFade = 1f;
        private float opaqueSourceBlend;
        private float opaqueDestinationBlend;
        private float opaqueSourceAlphaBlend;
        private float opaqueDestinationAlphaBlend;
        private float opaqueDepthWrite;
        private int opaqueRenderQueue;
        private string opaqueRenderType = string.Empty;

        public Transform Root => root.transform;
        internal Transform Lens { get; private set; } = null!;
        internal VrCameraButton[] ModeButtons { get; private set; } = Array.Empty<VrCameraButton>();
        internal VrCameraButton FieldOfViewDown { get; private set; } = null!;
        internal VrCameraButton FieldOfViewUp { get; private set; } = null!;
        internal VrCameraButton FlipButton { get; private set; } = null!;
        internal VrCameraButton CosmeticsButton { get; private set; } = null!;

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

        public bool WithinGrabReach(Vector3 hand)
        {
            Vector3 local = root.transform.InverseTransformPoint(hand);
            float across = Mathf.Abs(local.x) - BarOffset;
            float along = Mathf.Max(0f, Mathf.Abs(local.y) - BarHalfLength);
            return across * across + along * along + local.z * local.z <= GrabReach * GrabReach;
        }

        internal void SetFade(float fade)
        {
            if (Mathf.Approximately(fade, shownFade)) return;
            shownFade = fade;
            bool blend = fade < 1f;
            for (int i = 0; i < materials.Count; i++)
            {
                if (blend != blending) ApplyBlending(materials[i], materialDrawOrders[i], blend);
                Color color = materialColors[i];
                color.a = fade;
                materials[i].SetColor(BaseColorProperty, color);
            }
            blending = blend;
            foreach (TextMeshPro label in labels) label.alpha = fade;
        }

        private void ApplyBlending(Material material, int drawOrder, bool blend)
        {
            material.SetFloat(SourceBlendProperty, blend ? (float)BlendMode.SrcAlpha : opaqueSourceBlend);
            material.SetFloat(DestinationBlendProperty, blend ? (float)BlendMode.OneMinusSrcAlpha : opaqueDestinationBlend);
            material.SetFloat(SourceAlphaBlendProperty, blend ? (float)BlendMode.One : opaqueSourceAlphaBlend);
            material.SetFloat(DestinationAlphaBlendProperty, blend ? (float)BlendMode.OneMinusSrcAlpha : opaqueDestinationAlphaBlend);
            material.SetFloat(DepthWriteProperty, blend ? 0f : opaqueDepthWrite);
            material.SetOverrideTag(RenderTypeTag, blend ? TransparentRenderType : opaqueRenderType);
            material.SetShaderPassEnabled(DepthPass, !blend);
            material.renderQueue = blend ? (int)RenderQueue.Transparent + drawOrder : opaqueRenderQueue;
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
            ApplyCosmeticsLabel();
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

        private void SetMaterialColor(Material material, Color color)
        {
            materialColors[materials.IndexOf(material)] = color;
            color.a = shownFade;
            material.SetColor(BaseColorProperty, color);
        }

        internal void SetCosmeticsShown(bool shown)
        {
            if (shownCosmetics == shown) return;
            shownCosmetics = shown;
            CosmeticsButton.Renderer.sharedMaterial = shown ? cosmeticsActive : idleButton;
        }

        private void ApplyCosmeticsLabel()
        {
            Color color = shownMode == VrCameraMode.FirstPerson ? Color.white : FlipUnavailableColor;
            color.a = cosmeticsLabel.alpha;
            cosmeticsLabel.color = color;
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

        internal void SetScreenPower(float power)
        {
            screenPower = power;
            ApplyScreenShape();
        }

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
            Color color = Color.Lerp(Color.white, ScreenBlinkColor, screenBlink);
            color.a = shownFade;
            tintBlock.SetColor(BaseColorProperty, color);
            screenRenderer.SetPropertyBlock(tintBlock);
            screenTinted = true;
        }

        private void ApplyScreenShape()
        {
            float punch = VrCameraScreenPunch.Scale(screenPunch);
            Vector3 scale = screenPower >= 1f && punch == 1f
                ? Vector3.one
                : new Vector3(VrCameraScreenPower.Width(screenPower) * punch, VrCameraScreenPower.Height(screenPower) * punch, 1f);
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
            bodyTexture = AssetManager.LoadTexture(TextureResource, true) ?? throw new FileNotFoundException("The VR camera texture is missing.", TextureResource);

            var projection = new VrCameraProjection(parts["body"], parts["screen"]);
            bodyTint = new VrCameraBodyTint(bodyTexture, parts["body"], projection);
            idleButton = CreateMaterial(ButtonColor, ButtonDrawOrder);
            foreach (string partName in ModeButtonParts) AddActiveMaterial(parts[partName], projection);
            cosmeticsActive = AddActiveMaterial(parts[CosmeticsPart], projection);
            Place(parts["body"], "body", CreateTexturedMaterial(bodyTexture, 0), root.transform);
            ModelPart screenPart = parts["screen"];
            screenRenderer = Place(screenPart, "screen", CreateTexturedMaterial(previewTexture, ScreenDrawOrder), root.transform);
            screenRestPosition = screenPart.Pivot;
            screenCenter = screenPart.Mesh.bounds.center;

            ModeButtons = new[]
            {
                Button(parts, "button_first", "FIRST"),
                Button(parts, "button_third", "THIRD"),
                Button(parts, "button_follow", "FOLLOW"),
                Button(parts, "button_hand", "HAND")
            };
            FieldOfViewDown = Button(parts, "button_fovdown", "FOV -");
            FieldOfViewUp = Button(parts, "button_fovup", "FOV +");
            CosmeticsButton = Button(parts, "button_cosmetics", "COSMETICS");
            cosmeticsLabel = CosmeticsButton.Renderer.GetComponentInChildren<TextMeshPro>();
            cosmeticsLabel.enableAutoSizing = true;
            cosmeticsLabel.fontSizeMin = MinimumLabelFontSize;
            cosmeticsLabel.fontSizeMax = LabelFontSize;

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

        private void BuildFlipButton(Dictionary<string, ModelPart> parts)
        {
            flipAvailable = CreateMaterial(Color.white, IconDrawOrder);
            flipUnavailable = CreateMaterial(FlipUnavailableColor, IconDrawOrder);
            MeshRenderer cap = Place(parts["button_flip"], "button_flip", idleButton, root.transform);
            flipIcon = Place(parts["flip_icon"], "icon", flipAvailable, root.transform);
            flipIcon.transform.SetParent(cap.transform, true);
            Material iconLens = CreateMaterial(ButtonColor, IconLensDrawOrder);
            Place(parts["flip_dot"], "lens", iconLens, root.transform).transform.SetParent(cap.transform, true);
            FlipButton = new VrCameraButton(cap.transform, cap);
            buttons.Add(FlipButton);
        }

        private Material AddActiveMaterial(ModelPart part, VrCameraProjection projection)
        {
            Material material = CreateMaterial(UI.ColorSpace.Current.Color, ButtonDrawOrder);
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
            labels.Add(text);
            return text;
        }

        private Material CreateTexturedMaterial(Texture texture, int drawOrder)
        {
            Material material = CreateMaterial(Color.white, drawOrder);
            material.EnableKeyword(TextureKeyword);
            material.SetTexture(BaseMapProperty, texture);
            return material;
        }

        private Material CreateMaterial(Color color, int drawOrder)
        {
            var material = new Material(UberShader.ReferenceMaterial);
            material.SetColor(BaseColorProperty, color);
            opaqueSourceBlend = material.GetFloat(SourceBlendProperty);
            opaqueDestinationBlend = material.GetFloat(DestinationBlendProperty);
            opaqueSourceAlphaBlend = material.GetFloat(SourceAlphaBlendProperty);
            opaqueDestinationAlphaBlend = material.GetFloat(DestinationAlphaBlendProperty);
            opaqueDepthWrite = material.GetFloat(DepthWriteProperty);
            opaqueRenderQueue = material.renderQueue;
            opaqueRenderType = material.GetTag(RenderTypeTag, false);
            materials.Add(material);
            materialColors.Add(color);
            materialDrawOrders.Add(drawOrder);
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
