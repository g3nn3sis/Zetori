// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Player.Rig
{
    internal readonly struct RigSkin
    {
        private const int BaseMaterialIndex = 0;
        private const string AtlasToggle = "_USE_TEX_ARRAY_ATLAS";
        private const string AtlasMap = "_BaseMap_Atlas";
        private const string AtlasSlice = "_BaseMap_AtlasSlice";
        private const string BaseMap = "_BaseMap";
        private const string BaseColor = "_BaseColor";
        private const string EmissionKeyword = "_EMISSION";
        private const string EmissionMap = "_EmissionMap";
        private const string EmissionColor = "_EmissionColor";
        private const float VisibleBrightness = 0.02f;

        private RigSkin(Texture? texture, Color tint)
        {
            Texture = texture;
            Tint = tint;
        }

        internal Texture? Texture { get; }

        internal Color Tint { get; }

        internal static RigSkin Of(VRRig rig) => Of(rig.materialsToChangeTo, rig.setMatIndex, rig.playerColor);

        internal static RigSkin Of(Material[]? materials, int materialIndex, Color playerColor)
        {
            Material? tag = TagMaterial(materials, materialIndex);
            if (tag != null) return Tagged(tag);
            Material? fur = materials != null && materials.Length > BaseMaterialIndex ? materials[BaseMaterialIndex] : null;
            return new RigSkin(fur != null ? Surface(fur) : null, Opaque(playerColor));
        }

        private static Material? TagMaterial(Material[]? materials, int materialIndex) =>
            materials != null && materialIndex > BaseMaterialIndex && materialIndex < materials.Length ? materials[materialIndex] : null;

        private static RigSkin Tagged(Material material)
        {
            Texture? glow = material.IsKeywordEnabled(EmissionKeyword) ? TextureAt(material, EmissionMap) : null;
            if (glow != null) return new RigSkin(glow, Opaque(VisibleColor(material, EmissionColor)));
            return new RigSkin(Surface(material), Opaque(VisibleColor(material, BaseColor)));
        }

        private static Texture? Surface(Material material)
        {
            bool atlased = material.HasProperty(AtlasToggle) && material.GetFloat(AtlasToggle) > 0.5f;
            if (atlased && material.HasProperty(AtlasMap) && material.GetTexture(AtlasMap) is Texture2DArray atlas)
                return RigSwatchTextures.Get(atlas, Mathf.RoundToInt(material.GetFloat(AtlasSlice)));
            return TextureAt(material, BaseMap);
        }

        private static Texture? TextureAt(Material material, string property) =>
            material.HasProperty(property) ? material.GetTexture(property) : null;

        private static Color VisibleColor(Material material, string property)
        {
            if (!material.HasProperty(property)) return Color.white;
            Color color = material.GetColor(property);
            return color.maxColorComponent > VisibleBrightness ? color : Color.white;
        }

        private static Color Opaque(Color color)
        {
            color.a = 1f;
            return color;
        }
    }
}
