// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Shaders.Lamps
{
    internal sealed class GlowScanner
    {
        private const int PerFrame = 250;
        private const float LargestGlow = 7f;
        private const float DimmestGlow = 0.15f;
        private const float Strength = 0.9f;
        private const float RangePerMetre = 4f;
        private const float LeastRange = 2.5f;
        private const float MostRange = 9f;

        private static readonly int EmissionToggle = Shader.PropertyToID("_EmissionToggle");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private readonly List<Material> materials = new List<Material>();
        private readonly List<(Renderer Renderer, Vector3 Color)> found = new List<(Renderer Renderer, Vector3 Color)>();
        private Renderer[] waiting = Array.Empty<Renderer>();
        private int next;

        internal bool Busy => next < waiting.Length;

        internal void Begin()
        {
            waiting = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            next = 0;
            found.Clear();
        }

        internal void Continue()
        {
            int stop = Math.Min(waiting.Length, next + PerFrame);
            for (; next < stop; next++) Look(waiting[next]);
            if (!Busy) waiting = Array.Empty<Renderer>();
        }

        internal void Offer(LampBoard board, Vector3 viewer, float colorKept)
        {
            for (int i = 0; i < found.Count; i++)
            {
                (Renderer renderer, Vector3 color) = found[i];
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                Bounds bounds = renderer.bounds;
                float size = bounds.extents.magnitude;
                float range = Mathf.Clamp(size * RangePerMetre, LeastRange, MostRange);
                board.Offer(new Lamp(bounds.center, range, LampFinder.Softened(color, colorKept) * (Strength * Mathf.Clamp(size, 0.15f, 1.5f)), size), viewer);
            }
        }

        private void Look(Renderer renderer)
        {
            if (renderer == null || renderer.bounds.extents.magnitude > LargestGlow) return;
            renderer.GetSharedMaterials(materials);
            foreach (Material material in materials)
            {
                if (material == null || !material.HasProperty(EmissionToggle) || material.GetFloat(EmissionToggle) < 0.5f || !material.HasProperty(EmissionColor)) continue;
                Color glow = material.GetColor(EmissionColor).linear;
                if (glow.maxColorComponent < DimmestGlow) continue;
                float scale = Mathf.Min(1f, 2f / glow.maxColorComponent);
                found.Add((renderer, new Vector3(glow.r, glow.g, glow.b) * scale));
                return;
            }
        }
    }
}
