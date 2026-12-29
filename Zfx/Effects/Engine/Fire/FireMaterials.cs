// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Shared.Assets;

namespace Zetori.Zfx.Effects.Engine.Fire
{
    internal sealed class FireMaterials
    {
        private static readonly int Volume = Shader.PropertyToID("_FireVolume");
        private static readonly int Detail = Shader.PropertyToID("_FireDetail");
        private static readonly int Cull = Shader.PropertyToID("_FireCull");
        private static readonly int Test = Shader.PropertyToID("_FireTest");
        private static readonly int Sheet = Shader.PropertyToID("_EffectSheet");

        private static FireMaterials? shared;

        private FireMaterials(Shader fire, Shader coals, Shader plume)
        {
            Outside = Flame(fire, CullMode.Back, CompareFunction.LessEqual);
            Inside = Flame(fire, CullMode.Front, CompareFunction.Always);
            Coals = Create(coals);
            Plume = Create(plume);
            Plume.SetTexture(Sheet, ShaderLibrary.Picture(ShaderLibrary.Plume));
        }

        internal static FireMaterials? Shared
        {
            get
            {
                if (shared != null) return shared;
                if (ShaderLibrary.Find(ShaderLibrary.Fire) is not { } fire || ShaderLibrary.Find(ShaderLibrary.Coals) is not { } coals || ShaderLibrary.Find(ShaderLibrary.FirePlume) is not { } plume) return null;
                return shared = new FireMaterials(fire, coals, plume);
            }
        }

        internal Material Outside { get; }

        internal Material Inside { get; }

        internal Material Coals { get; }

        internal Material Plume { get; }

        private static Material Flame(Shader shader, CullMode cull, CompareFunction test)
        {
            Material material = Create(shader);
            material.SetTexture(Volume, ShaderLibrary.Volume(ShaderLibrary.FireVolume));
            material.SetTexture(Detail, ShaderLibrary.Volume(ShaderLibrary.DetailVolume));
            material.SetFloat(Cull, (float)cull);
            material.SetFloat(Test, (float)test);
            return material;
        }

        private static Material Create(Shader shader) => new Material(shader) { name = $"Zetori {shader.name}", hideFlags = HideFlags.HideAndDontSave };
    }
}
