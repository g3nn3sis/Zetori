// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Zfx.Effects.Engine.Drawing;

namespace Zetori.Zfx.Effects.Engine.Fire
{
    internal sealed class FireBody : IDisposable
    {
        private const float CoalWidth = 0.95f;
        private const float CoalHeight = 0.55f;
        private const float CoalDepth = 0.16f;
        private const float PlumeHeight = 2.6f;
        private const float PlumeWidth = 1.3f;
        private const float PlumeStart = 0.42f;
        private const float LeastSteps = 10f;
        private const float MostSteps = 48f;
        private const float StepsForSize = 1.4f;
        private const float InsideMargin = 0.06f;
        private const float Shown = 0.01f;

        private static readonly int State = Shader.PropertyToID("_FireState");
        private static readonly int Tint = Shader.PropertyToID("_FireTint");
        private static readonly int LeanBy = Shader.PropertyToID("_FireLean");
        private static readonly int Steps = Shader.PropertyToID("_FireSteps");

        private static MaterialPropertyBlock? block;

        private readonly FireMaterials materials;
        private readonly GameObject holder;
        private readonly MeshRenderer flame;
        private readonly MeshRenderer? coals;
        private readonly MeshRenderer? plume;
        private readonly float width;
        private readonly float seed = EffectDice.Share();
        private bool hidden;

        internal FireBody(Transform root, FireMaterials materials, float width, bool large)
        {
            this.materials = materials;
            this.width = width;
            holder = new GameObject("Zetori Fire") { layer = root.gameObject.layer };
            holder.transform.SetParent(root, false);
            flame = Part("flame", EffectShapes.Tub, materials.Outside);
            if (!large) return;
            coals = Part("coals", EffectShapes.Of(EffectShape.Box), materials.Coals);
            plume = Part("smoke", EffectShapes.Pane, materials.Plume);
        }

        internal Vector3 Lean { get; set; }

        internal void SetHidden(bool wanted)
        {
            hidden = wanted;
            foreach (MeshRenderer part in holder.GetComponentsInChildren<MeshRenderer>(true)) part.forceRenderingOff = wanted;
        }

        internal void Show(in EffectCue cue, FireLife life, float brightness, float pace, Color? tint, Vector3 viewer, float detail)
        {
            float height = cue.Scale;
            block ??= new MaterialPropertyBlock();
            Vector4 dye = tint is Color own ? new Vector4(own.linear.r, own.linear.g, own.linear.b, 1f) : Vector4.zero;
            Vector3 toward = viewer - cue.Place;
            float size = height / Mathf.Max(0.2f, toward.magnitude);
            Draw(flame, life.Flame > Shown, cue.Place, new Vector3(height * width, height, height * width), new Vector4(life.Flame, seed, brightness, pace), dye, Mathf.Lerp(LeastSteps, MostSteps, size * StepsForSize) * detail);
            bool inside = Mathf.Abs(toward.x) < height * (width * 0.5f + InsideMargin) && Mathf.Abs(toward.z) < height * (width * 0.5f + InsideMargin) && toward.y > -InsideMargin && toward.y < height + InsideMargin;
            flame.sharedMaterial = inside ? materials.Inside : materials.Outside;
            if (coals != null) Draw(coals, life.Coals > Shown, cue.Place + new Vector3(0f, height * (CoalHeight * 0.5f - CoalDepth), 0f), new Vector3(height * CoalWidth, height * CoalHeight, height * CoalWidth), new Vector4(life.Coals, seed, brightness, pace), dye, 0f);
            if (plume != null) Draw(plume, life.Smoke > Shown, cue.Place + new Vector3(0f, height * PlumeStart * life.Flame, 0f), new Vector3(height * PlumeWidth, height * PlumeHeight, 1f), new Vector4(life.Smoke, seed, life.Flame * brightness, pace), dye, 0f);
        }

        public void Dispose()
        {
            if (holder != null) UnityEngine.Object.Destroy(holder);
        }

        internal void Rest()
        {
            flame.enabled = false;
            if (coals != null) coals.enabled = false;
            if (plume != null) plume.enabled = false;
        }

        private MeshRenderer Part(string name, Mesh mesh, Material material)
        {
            var part = new GameObject(name) { layer = holder.layer };
            part.transform.SetParent(holder.transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;
            return renderer;
        }

        private void Draw(MeshRenderer part, bool shown, Vector3 place, Vector3 size, Vector4 state, Vector4 dye, float steps)
        {
            part.enabled = shown;
            if (!shown) return;
            part.forceRenderingOff = hidden;
            part.transform.localPosition = place;
            part.transform.localScale = size;
            block!.Clear();
            block.SetVector(State, state);
            block.SetVector(Tint, dye);
            block.SetVector(LeanBy, Lean);
            if (steps > 0f) block.SetFloat(Steps, Mathf.Max(LeastSteps, steps));
            part.SetPropertyBlock(block);
        }
    }
}
