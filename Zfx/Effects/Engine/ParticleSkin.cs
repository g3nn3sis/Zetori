// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Effects.Engine.Drawing;

namespace Zetori.Zfx.Effects.Engine
{
    internal sealed class ParticleSkin
    {
        private static readonly Dictionary<StandIn, Material?> Materials = new Dictionary<StandIn, Material?>();
        private static readonly List<ParticleSystemVertexStream> Given = new List<ParticleSystemVertexStream>();
        private static readonly HashSet<int> Worn = new HashSet<int>();

        private static MaterialPropertyBlock? block;

        private readonly ParticleSystemRenderer renderer;
        private readonly StandIn part;
        private readonly int id;
        private readonly float width;
        private ParticleSystemVertexStream[]? gameStreams;
        private Material? gameMaterial;
        private bool gameInstancing;
        private bool shines;

        internal ParticleSkin(ParticleSystemRenderer renderer, StandIn part, float width)
        {
            this.width = width;
            this.renderer = renderer;
            this.part = part;
            id = renderer.GetInstanceID();
        }

        internal static bool AnyWorn => Worn.Count > 0;

        internal float Growth => part switch
        {
            StandIn.Smoke => Mathf.Lerp(2.6f, 1.35f, Mathf.InverseLerp(0.1f, 0.4f, width)),
            StandIn.Ember => 2f,
            StandIn.Spark => 2.2f,
            StandIn.Flake => 0.6f,
            StandIn.Drop => 1.2f,
            StandIn.Rain => 1.3f,
            _ => 1f
        };

        internal bool Wear(float brightness)
        {
            if (renderer == null || MaterialFor(part) is not { } material) return false;
            if (gameStreams == null)
            {
                gameMaterial = renderer.sharedMaterial;
                gameInstancing = renderer.enableGPUInstancing;
                renderer.GetActiveVertexStreams(Given);
                gameStreams = Given.ToArray();
                Worn.Add(id);
            }
            renderer.enableGPUInstancing = false;
            renderer.SetActiveVertexStreams(EffectLayer.VertexStreams);
            renderer.sharedMaterial = material;
            Shine(brightness);
            return true;
        }

        internal void TakeOff()
        {
            Worn.Remove(id);
            if (gameStreams == null || renderer == null) return;
            Shine(1f);
            Given.Clear();
            Given.AddRange(gameStreams);
            renderer.SetActiveVertexStreams(Given);
            renderer.enableGPUInstancing = gameInstancing;
            renderer.sharedMaterial = gameMaterial;
            gameStreams = null;
        }

        private void Shine(float brightness)
        {
            if (brightness == 1f && !shines) return;
            shines = brightness != 1f;
            block ??= new MaterialPropertyBlock();
            block.Clear();
            block.SetFloat(EffectMaterials.Glow, brightness);
            renderer.SetPropertyBlock(shines ? block : null);
        }

        private static Material? MaterialFor(StandIn part)
        {
            if (Materials.TryGetValue(part, out Material? kept) && kept != null) return kept;
            (EffectLook look, float softness, float strength, Color tint) = part switch
            {
                StandIn.Smoke => (EffectLook.Puff, 0.3f, 1f, new Color(1f, 1f, 1f, 0.38f)),
                StandIn.Ember => (EffectLook.Spark, 0.03f, 1.3f, Color.white),
                StandIn.Spark => (EffectLook.Spark, 0.05f, 1.7f, Color.white),
                StandIn.Flake => (EffectLook.Flake, 0.05f, 1f, Color.white),
                StandIn.Rain => (EffectLook.Streak, 0.1f, 1f, new Color(1f, 1f, 1f, 0.7f)),
                StandIn.Drop => (EffectLook.Bead, 0.01f, 1f, Color.white),
                StandIn.Clump => (EffectLook.Snow, 0f, 22f, Color.white),
                StandIn.Arc => (EffectLook.Arc, 0f, 1f, Color.white),
                StandIn.Crumb => (EffectLook.Stone, 0f, 24f, Color.white),
                _ => (EffectLook.Molten, 0f, 26f, new Color(1f, 0.5f, 0.14f))
            };
            Material? material = EffectMaterials.Create(look);
            if (material != null)
            {
                material.SetFloat(EffectMaterials.Softness, softness);
                material.SetFloat(EffectMaterials.Strength, strength);
                material.SetColor(EffectMaterials.Tint, tint);
            }
            Materials[part] = material;
            return material;
        }
    }
}
