// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Shared.Assets;

namespace Zetori.Sky.Rendering
{
    internal sealed class SkySurfaces : IDisposable
    {
        private const string PortalShader = "Gorilla/DayNightLerpPortalSky";
        private const string BackdropShader = "GorillaTag/SkyboxLerp";

        private static readonly int FarDepth = Shader.PropertyToID("_ZetoriSkyDepth");
        private static readonly int WritesDepth = Shader.PropertyToID("_ZetoriSkyWrite");
        private static readonly HashSet<string> GameShaders = new HashSet<string>(StringComparer.Ordinal)
        {
            "Gorilla/DayNightLerpSkyMaterial",
            "Gorilla/DayNightLerpSky2Material",
            "Gorilla/DayNightLerpSky3Material",
            PortalShader,
            BackdropShader
        };

        private readonly Dictionary<Material, Shader> replaced = new Dictionary<Material, Shader>();

        internal int Count => replaced.Count;

        internal void Replace()
        {
            Shader? sky = ShaderLibrary.Find(ShaderLibrary.Sky);
            if (sky == null) return;
            foreach (Material material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (material == null || material.shader == null || !GameShaders.Contains(material.shader.name)) continue;
                Shader original = material.shader;
                replaced[material] = original;
                material.shader = sky;
                material.SetFloat(FarDepth, original.name == PortalShader ? 0f : 1f);
                material.SetFloat(WritesDepth, original.name == BackdropShader ? 0f : 1f);
            }
            Log.Debug($"Painting {replaced.Count} sky materials.");
        }

        internal void Borrow()
        {
            if (replaced.Count == 0)
            {
                Replace();
                return;
            }
            if (ShaderLibrary.Find(ShaderLibrary.Sky) is not { } sky) return;
            foreach (Material material in replaced.Keys)
                if (material != null) material.shader = sky;
        }

        internal void GiveBack()
        {
            foreach (KeyValuePair<Material, Shader> entry in replaced)
                if (entry.Key != null && entry.Value != null) entry.Key.shader = entry.Value;
        }

        internal void Restore()
        {
            GiveBack();
            replaced.Clear();
        }

        public void Dispose() => Restore();
    }
}
