// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Base;
using Zetori.GameCamera.Vr.Preview;
using Zetori.Hud;
using Zetori.UI.Icons;
using Zetori.Shared.Assets;
using Zetori.Shared.Vr;
using Zetori.UI.Gradients;

namespace Zetori.UI.InGame
{
    internal sealed class InGameModel : IDisposable, IGrabbable
    {
        private const string ModelName = "In-Game Panel";
        private const string MeshResource = "Zetori.Models.in_game_panel.zmdl";
        private const float HandleOffset = 0.262f;
        private const float HandleHalfLength = 0.105f;
        private const float HandleReach = 0.075f;
        private const float PreviewHandleHalfWidth = 0.022f;
        private const float MinimumScale = 0.001f;
        private const float KeyboardHingeHeight = -0.185f;
        private const float KeyboardHingeDepth = -0.03f;
        private const float KeyboardTilt = 40f;
        private const float RimBoostLift = 0.65f;
        private const int GradientTextureSize = 64;
        private const string TextureKeyword = "_USE_TEXTURE";
        private const int BlendedQueue = (int)RenderQueue.Transparent - 10;

        private static readonly Color32[] GradientPixels = new Color32[GradientTextureSize * GradientTextureSize];
        private static readonly Color32[] GradientLookup = new Color32[GradientTextureSize * 2 - 1];
        private static readonly bool[] GradientLookupFilled = new bool[GradientTextureSize * 2 - 1];
        private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapProperty = Shader.PropertyToID("_BaseMap");
        private static readonly int DepthTestProperty = Shader.PropertyToID("unity_GUIZTestMode");
        private static readonly Color BodyColor = new Color(0.12f, 0.12f, 0.14f);
        internal static readonly Color FaceColor = new Color(0.03f, 0.03f, 0.04f);
        private static readonly Color HandleColor = new Color(0.2f, 0.22f, 0.26f);

        private readonly GameObject root;
        private readonly Transform shell;
        private readonly List<Material> materials = new List<Material>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly List<Renderer> rimRenderers = new List<Renderer>();
        private Material rimMaterial = null!;
        private Material gradientMaterial = null!;
        private Texture2D? gradientTexture;
        private Material? shownRimMaterial;
        private Color32? shownAccent;
        private float shownBoost;
        private float rimBoost;
        private float shownKeyboardOpen = 1f;
        private float expansion = 1f;
        private int bakedVersion = -1;
        private GradientDirection bakedDirection;
        private float bakedPhase;
        private bool hiddenFromView;

        public Transform Root => root.transform;
        public Color SurfaceColor => FaceColor;
        public ColorWheel Wheel { get; } = new ColorWheel();
        public GradientRamp Gradient => PanelGradient.Ramp;
        public TMPro.TMP_FontAsset? Font => HudFonts.VrPanelFont;

        public Mesh? CreateIcon(int id) => IconLibrary.CreateMesh((IconGlyph)id);

        public Transform Content { get; }
        public Transform Keyboard { get; }
        public Mesh Quad { get; }
        internal bool Shown => root.activeSelf;
        internal bool HiddenFromView => hiddenFromView;
        internal Material? RimMaterial => shownRimMaterial;
        internal float Expansion => expansion;

        private InGameModel(string rootName)
        {
            root = new GameObject(rootName);
            UnityEngine.Object.DontDestroyOnLoad(root);
            root.SetActive(false);
            shell = new GameObject("shell").transform;
            shell.SetParent(root.transform, false);
            var content = new GameObject("content");
            content.transform.SetParent(root.transform, false);
            Content = content.transform;
            Keyboard = CreateKeyboardPlane(root.transform);
            Quad = CreateQuad();
        }

        internal static InGameModel CreateSurface(string rootName) => new InGameModel(rootName);

        internal static InGameModel Create(string rootName)
        {
            var model = new InGameModel(rootName);
            try
            {
                model.Build();
                return model;
            }
            catch
            {
                model.Dispose();
                throw;
            }
        }

        public Material CreateMaterial(Color color)
        {
            var material = new Material(UberShader.ReferenceMaterial);
            material.SetColor(BaseColorProperty, color);
            materials.Add(material);
            return material;
        }

        public Material CreateBlendedMaterial()
        {
            var material = new Material(Canvas.GetDefaultCanvasMaterial()) { renderQueue = BlendedQueue };
            material.SetFloat(DepthTestProperty, (float)CompareFunction.LessEqual);
            materials.Add(material);
            return material;
        }

        public void Adopt(Mesh mesh) => meshes.Add(mesh);

        public Mesh CreateQuad()
        {
            var mesh = new Mesh
            {
                name = "Zetori Panel Quad",
                vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) },
                normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back },
                uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) },
                triangles = new[] { 0, 3, 2, 0, 2, 1 }
            };
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            return mesh;
        }

        public void Register(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.forceRenderingOff = hiddenFromView;
            renderers.Add(renderer);
        }

        internal void SetHiddenFromView(bool hidden)
        {
            if (hidden == hiddenFromView) return;
            hiddenFromView = hidden;
            foreach (Renderer renderer in renderers)
                if (renderer != null) renderer.forceRenderingOff = hidden;
        }

        internal void SetAccent(Color32 accent)
        {
            UseRimMaterial(rimMaterial);
            if (shownAccent is Color32 shown && shown.r == accent.r && shown.g == accent.g && shown.b == accent.b && shownBoost == rimBoost) return;
            shownAccent = accent;
            shownBoost = rimBoost;
            rimMaterial.SetColor(BaseColorProperty, Color.Lerp(accent, Color.white, rimBoost * RimBoostLift));
        }

        internal void SetRimBoost(float boost) => rimBoost = Mathf.Clamp01(boost);

        internal void SetRimGradient()
        {
            UseRimMaterial(gradientMaterial);
            float phase = PanelGradient.Phase;
            if (gradientTexture == null || (bakedVersion == PanelGradient.Version && bakedDirection == PanelGradient.Direction && Mathf.Approximately(bakedPhase, phase))) return;
            bakedVersion = PanelGradient.Version;
            bakedDirection = PanelGradient.Direction;
            bakedPhase = phase;
            BakeGradient(gradientTexture);
        }

        internal void SetScale(float scale, Vector2 deformation)
        {
            float uniform = Mathf.Max(MinimumScale, scale);
            var size = new Vector3(uniform * deformation.x, uniform * deformation.y, uniform);
            if (root.transform.localScale != size) root.transform.localScale = size;
        }

        internal void SetExpansion(float shown, float laidOut)
        {
            expansion = shown;
            SetPlanarScale(shell, shown);
            SetPlanarScale(Content, shown / laidOut);
            var hinge = new Vector3(0f, KeyboardHingeHeight - InGameMetrics.FaceHalfHeight * (shown - 1f), KeyboardHingeDepth);
            if (Keyboard.localPosition != hinge) Keyboard.localPosition = hinge;
        }

        public void SetKeyboardOpen(float amount)
        {
            if (amount == shownKeyboardOpen) return;
            shownKeyboardOpen = amount;
            Keyboard.localRotation = Quaternion.Euler(KeyboardTilt * amount, 0f, 0f);
        }

        internal void Show()
        {
            if (!root.activeSelf) root.SetActive(true);
        }

        internal void Hide()
        {
            if (root.activeSelf) root.SetActive(false);
        }

        internal void OfferHandlesToPreview()
        {
            var handle = new Vector2(PreviewHandleHalfWidth, HandleHalfLength * expansion);
            VrPreview.Offer(PreviewTarget.On(Root, new Vector3(-HandleOffset * expansion, 0f, 0f), handle, true));
            VrPreview.Offer(PreviewTarget.On(Root, new Vector3(HandleOffset * expansion, 0f, 0f), handle, true));
        }

        public bool WithinGrabReach(Vector3 hand)
        {
            Vector3 local = root.transform.InverseTransformPoint(hand);
            float along = Mathf.Max(0f, Mathf.Abs(local.y) - HandleHalfLength * expansion);
            float across = Mathf.Abs(local.x) - HandleOffset * expansion;
            return across * across + along * along + local.z * local.z <= HandleReach * HandleReach;
        }

        private void Build()
        {
            byte[] data = EmbeddedResources.Read(MeshResource) ?? throw new FileNotFoundException("The in-game panel model is missing.", MeshResource);
            Dictionary<string, ModelPart> parts = ModelFile.Read(data, ModelName);
            foreach (ModelPart part in parts.Values) meshes.Add(part.Mesh);
            Material body = CreateMaterial(BodyColor);
            Material handle = CreateMaterial(HandleColor);
            rimMaterial = CreateMaterial(ColorSpace.Current.Color);
            gradientMaterial = CreateGradientMaterial();
            Bounds rimBounds = PanelBounds(parts["rim"]);
            ApplyPlanarUvs(parts["rim"], rimBounds);
            ApplyPlanarUvs(parts["logo"], rimBounds);
            Place(parts["body"], "body", body);
            Place(parts["face"], "face", CreateMaterial(FaceColor));
            rimRenderers.Add(Place(parts["rim"], "rim", rimMaterial));
            rimRenderers.Add(Place(parts["logo"], "logo", rimMaterial));
            shownRimMaterial = rimMaterial;
            Place(parts["handle_left"], "handle_left", handle);
            Place(parts["handle_right"], "handle_right", handle);
        }

        private Material CreateGradientMaterial()
        {
            Material material = CreateMaterial(Color.white);
            material.EnableKeyword(TextureKeyword);
            gradientTexture = new Texture2D(GradientTextureSize, GradientTextureSize, TextureFormat.ARGB32, false)
            {
                name = "_Zetori In-Game Panel Gradient",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            material.SetTexture(BaseMapProperty, gradientTexture);
            return material;
        }

        private static void BakeGradient(Texture2D texture)
        {
            GradientDirection direction = PanelGradient.Direction;
            Array.Clear(GradientLookupFilled, 0, GradientLookupFilled.Length);
            for (int row = 0; row < GradientTextureSize; row++)
            {
                float v = 1f - (row + 0.5f) / GradientTextureSize;
                for (int column = 0; column < GradientTextureSize; column++)
                {
                    int key = GradientKey(direction, column, row);
                    if (!GradientLookupFilled[key])
                    {
                        GradientLookup[key] = PanelGradient.SampleAt((column + 0.5f) / GradientTextureSize, v);
                        GradientLookupFilled[key] = true;
                    }
                    GradientPixels[row * GradientTextureSize + column] = GradientLookup[key];
                }
            }
            texture.SetPixels32(GradientPixels);
            texture.Apply(false);
        }

        private static int GradientKey(GradientDirection direction, int column, int row) => direction switch
        {
            GradientDirection.Vertical => row,
            GradientDirection.DiagonalDown => column - row + GradientTextureSize - 1,
            GradientDirection.DiagonalUp => column + row,
            _ => column
        };

        private static Bounds PanelBounds(ModelPart part)
        {
            Vector3[] vertices = part.Mesh.vertices;
            var bounds = new Bounds(part.Pivot + vertices[0], Vector3.zero);
            for (int i = 1; i < vertices.Length; i++) bounds.Encapsulate(part.Pivot + vertices[i]);
            return bounds;
        }

        private static void ApplyPlanarUvs(ModelPart part, Bounds bounds)
        {
            Vector3[] vertices = part.Mesh.vertices;
            var uvs = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 local = part.Pivot + vertices[i];
                uvs[i] = new Vector2(Mathf.InverseLerp(bounds.min.x, bounds.max.x, local.x), Mathf.InverseLerp(bounds.min.y, bounds.max.y, local.y));
            }
            part.Mesh.uv = uvs;
        }

        private void UseRimMaterial(Material material)
        {
            if (shownRimMaterial == material) return;
            shownRimMaterial = material;
            foreach (Renderer renderer in rimRenderers)
                if (renderer != null) renderer.sharedMaterial = material;
        }

        private Renderer Place(ModelPart part, string name, Material material)
        {
            var partObject = new GameObject(name);
            partObject.transform.SetParent(shell, false);
            partObject.transform.localPosition = part.Pivot;
            partObject.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            var renderer = partObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            Register(renderer);
            return renderer;
        }

        private static void SetPlanarScale(Transform target, float scale)
        {
            var size = new Vector3(scale, scale, 1f);
            if (target.localScale != size) target.localScale = size;
        }

        private static Transform CreateKeyboardPlane(Transform parent)
        {
            Transform plane = new GameObject("keyboard").transform;
            plane.SetParent(parent, false);
            plane.localPosition = new Vector3(0f, KeyboardHingeHeight, KeyboardHingeDepth);
            plane.localRotation = Quaternion.Euler(KeyboardTilt, 0f, 0f);
            return plane;
        }

        public void Dispose()
        {
            Wheel.Dispose();
            foreach (Material material in materials)
                if (material != null) UnityEngine.Object.Destroy(material);
            materials.Clear();
            foreach (Mesh mesh in meshes)
                if (mesh != null) UnityEngine.Object.Destroy(mesh);
            meshes.Clear();
            renderers.Clear();
            rimRenderers.Clear();
            if (gradientTexture != null) UnityEngine.Object.Destroy(gradientTexture);
            if (root != null) UnityEngine.Object.Destroy(root);
        }
    }
}
