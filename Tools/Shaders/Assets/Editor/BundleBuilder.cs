// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Zetori.Tools.Shaders.Assets.Editor
{
    public static class BundleBuilder
    {
        private const string BundleName = "zetori.shaders";

        private static readonly string[] Shaders = { "Assets/Zetori/Zfx.shader", "Assets/Zetori/ZetoriSky.shader", "Assets/Zetori/ZetoriSkyMap.shader", "Assets/Zetori/ZfxSurface.shader", "Assets/Zetori/ZfxEffect.shader", "Assets/Zetori/ZfxEffectBend.shader", "Assets/Zetori/ZfxEffectSolid.shader", "Assets/Zetori/ZfxEffectGlow.shader" };

        private static readonly (string Path, TextureImporterFormat Format)[] Pictures =
        {
            ("Assets/Zetori/Effects/flame.png", TextureImporterFormat.BC4),
            ("Assets/Zetori/Effects/smoke.png", TextureImporterFormat.BC7),
            ("Assets/Zetori/Effects/splash.png", TextureImporterFormat.BC7)
        };

        public static void Build()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
            PlayerSettings.stereoRenderingPath = StereoRenderingPath.Instancing;
            UsePipeline();
            string output = Path.GetFullPath("Build");
            Directory.CreateDirectory(output);
            foreach (string path in Shaders)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                foreach (ShaderMessage message in ShaderUtil.GetShaderMessages(shader))
                    Debug.Log($"ZETORI {message.severity} {message.file}:{message.line} {message.message}");
                if (ShaderUtil.ShaderHasError(shader)) throw new BuildFailedException($"{path} does not compile.");
            }
            foreach ((string path, TextureImporterFormat format) in Pictures) Import(path, format);
            string[] assets = Shaders.Concat(Pictures.Select(picture => picture.Path)).ToArray();
            var build = new AssetBundleBuild { assetBundleName = BundleName, assetNames = assets, addressableNames = assets.Select(Path.GetFileNameWithoutExtension).ToArray() };
            AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(output, new[] { build }, BuildAssetBundleOptions.None, BuildTarget.StandaloneWindows64);
            if (manifest == null) throw new BuildFailedException("The shader bundle was not built.");
            Debug.Log($"ZETORI built {new FileInfo(Path.Combine(output, BundleName)).Length} bytes");
        }

        public static void ImportPictures()
        {
            foreach ((string path, TextureImporterFormat format) in Pictures) Import(path, format);
        }

        private static void Import(string path, TextureImporterFormat format)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = format == TextureImporterFormat.BC4 ? TextureImporterType.SingleChannel : TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
            importer.SetTextureSettings(settings);
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 2048, format = format });
            importer.SaveAndReimport();
        }

        private static void UsePipeline()
        {
            const string folder = "Assets/Generated";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Generated");
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, folder + "/Renderer.asset");
            UniversalRenderPipelineAsset pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, folder + "/Pipeline.asset");
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            AssetDatabase.SaveAssets();
        }

        private sealed class BuildFailedException : System.Exception
        {
            internal BuildFailedException(string message) : base(message) { }
        }
    }
}
