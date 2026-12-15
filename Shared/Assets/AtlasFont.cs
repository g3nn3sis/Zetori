// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using CoreAtlasPopulationMode = UnityEngine.TextCore.Text.AtlasPopulationMode;
using CoreCharacter = UnityEngine.TextCore.Text.Character;
using CoreFontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace Zetori.Shared.Assets
{
    internal static class AtlasFont
    {
        private const int SamplingPointSize = 90;
        private const string SettingsType = "UnityEngine.RuntimeTextSettings";
        private const string LookupType = "UnityEngine.TextCore.Text.TextSettings";

        private static Font? template;

        internal static Font Create(TMP_FontAsset source)
        {
            CoreFontAsset asset = Copy(source);
            var font = new Font($"Zetori {source.name}") { hideFlags = HideFlags.HideAndDontSave };
            Register(font, asset);
            return font;
        }

        private static CoreFontAsset Copy(TMP_FontAsset source)
        {
            Dictionary<uint, Glyph> glyphs = source.glyphLookupTable;
            template ??= new Font(BundledFonts.AnyFile) { hideFlags = HideFlags.HideAndDontSave };
            CoreFontAsset asset = CoreFontAsset.CreateFontAsset(template, SamplingPointSize, source.atlasPadding, source.atlasRenderMode,
                source.atlasWidth, source.atlasHeight, CoreAtlasPopulationMode.Static);
            UnityEngine.Object.Destroy(asset.atlasTextures[0]);
            asset.hideFlags = HideFlags.HideAndDontSave;
            asset.faceInfo = source.faceInfo;
            asset.atlasTextures = source.atlasTextures;
            asset.glyphTable.Clear();
            asset.glyphTable.AddRange(source.glyphTable);
            asset.characterTable.Clear();
            foreach (TMP_Character character in source.characterTable)
                if (glyphs.TryGetValue(character.glyphIndex, out Glyph glyph))
                    asset.characterTable.Add(new CoreCharacter(character.unicode, asset, glyph));
            Paint(asset.material, source);
            asset.ReadFontAssetDefinition();
            return asset;
        }

        private static void Paint(Material material, TMP_FontAsset source)
        {
            material.hideFlags = HideFlags.HideAndDontSave;
            material.SetTexture("_MainTex", source.atlasTextures[0]);
            material.SetFloat("_TextureWidth", source.atlasWidth);
            material.SetFloat("_TextureHeight", source.atlasHeight);
            if (material.HasProperty("_GradientScale") && source.material.HasProperty("_GradientScale"))
                material.SetFloat("_GradientScale", source.material.GetFloat("_GradientScale"));
        }

        private static void Register(Font font, CoreFontAsset asset)
        {
            object settings = AccessTools.Property(AccessTools.TypeByName(SettingsType), "defaultTextSettings").GetValue(null);
            Type type = AccessTools.TypeByName(LookupType);
            FieldInfo field = AccessTools.Field(type, "m_FontLookup");
            if (field.GetValue(settings) is not Dictionary<int, CoreFontAsset> lookup)
            {
                lookup = new Dictionary<int, CoreFontAsset>();
                field.SetValue(settings, lookup);
                AccessTools.Method(type, "InitializeFontReferenceLookup").Invoke(settings, null);
            }
            lookup[font.GetHashCode()] = asset;
        }
    }
}
