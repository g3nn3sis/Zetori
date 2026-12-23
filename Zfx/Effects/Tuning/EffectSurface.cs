// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Tuning
{
    internal sealed class EffectSurface
    {
        private static readonly int[] Colors = { Shader.PropertyToID("_BaseColor"), Shader.PropertyToID("_TintColor"), Shader.PropertyToID("_Color") };
        private static readonly HashSet<int> Adjusted = new HashSet<int>();
        private static readonly List<Material> Materials = new List<Material>();

        private static MaterialPropertyBlock? block;

        private readonly Renderer renderer;
        private readonly int id;
        private int slots;

        internal EffectSurface(Renderer renderer)
        {
            this.renderer = renderer;
            id = renderer.GetInstanceID();
        }

        internal static bool IsAdjusted(Renderer renderer) => Adjusted.Contains(renderer.GetInstanceID());

        internal void Adjust(in EffectTuning tuning, Color tint, bool pictured)
        {
            if (renderer == null) return;
            if (tuning.Brightness == 1f && !tuning.Recolors)
            {
                Release();
                return;
            }
            block ??= new MaterialPropertyBlock();
            renderer.GetSharedMaterials(Materials);
            slots = Materials.Count;
            for (int i = 0; i < slots; i++)
            {
                if (Materials[i] == null) continue;
                Fill(block, Materials[i], tuning, tint, pictured);
                renderer.SetPropertyBlock(block, i);
            }
            Adjusted.Add(id);
        }

        private void Release()
        {
            if (!Adjusted.Remove(id)) return;
            for (int i = 0; i < slots; i++) renderer.SetPropertyBlock(null, i);
        }

        private static void Fill(MaterialPropertyBlock block, Material material, in EffectTuning tuning, Color tint, bool pictured)
        {
            block.Clear();
            if (pictured && tuning.Recolors) GreyPictures.Use(material, block);
            foreach (int color in Colors)
            {
                if (!material.HasColor(color)) continue;
                Color game = material.GetColor(color);
                block.SetColor(color, EffectColors.Brighten(tuning.Recolors ? EffectColors.Tint(game, tint) : game, tuning.Brightness));
            }
        }
    }
}
