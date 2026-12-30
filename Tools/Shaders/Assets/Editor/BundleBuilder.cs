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
        private const string BundleName = "zetori.shaders", InterfaceBundle = "zetori-interface.shaders";

        private static readonly string[] Interface = { "Assets/Zetori/ZetoriPane.shader" };

        private static readonly string[] Shaders = { "Assets/Zetori/Zfx.shader", "Assets/Zetori/ZetoriSky.shader", "Assets/Zetori/ZetoriSkyMap.shader", "Assets/Zetori/ZfxSurface.shader", "Assets/Zetori/ZfxPrint.shader", "Assets/Zetori/ZfxBlocks.shader", "Assets/Zetori/ZfxEffect.shader", "Assets/Zetori/ZfxEffectBend.shader", "Assets/Zetori/ZfxEffectSolid.shader", "Assets/Zetori/ZfxEffectGlow.shader", "Assets/Zetori/ZfxEffectPatch.shader", "Assets/Zetori/ZfxFire.shader", "Assets/Zetori/ZfxTaggedSkin.shader", "Assets/Zetori/ZfxCoals.shader", "Assets/Zetori/ZfxPlume.shader", "Assets/Zetori/ZfxCutout.shader" };

        private static readonly (string Path, TextureImporterFormat Format)[] Pictures =
        {
            ("Assets/Zetori/Effects/plume.png", TextureImporterFormat.BC7),
            ("Assets/Zetori/Effects/impact.png", TextureImporterFormat.BC7),
            ("Assets/Zetori/Effects/burst.png", TextureImporterFormat.BC7),
            ("Assets/Zetori/Effects/smoke.png", TextureImporterFormat.BC7),
            ("Assets/Zetori/Effects/splash.png", TextureImporterFormat.BC7)
        };

        private static readonly (string Path, int Width, int Height, int Depth, int Columns, bool Squeezed)[] Volumes =
        {
            ("Assets/Zetori/Effects/fire.png", 384, 384, 96, 12, true),
            ("Assets/Zetori/Effects/detail.png", 32, 32, 32, 8, false)
        };

        private const string Compute = "Assets/Zetori/ZfxMapLight.compute";

        private static readonly string[] Layers = { "Assets/Zetori/Materials/snow.png", "Assets/Zetori/Materials/rock.png", "Assets/Zetori/Materials/bark.png", "Assets/Zetori/Materials/planks.png" };

        public static void Build()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
            PlayerSettings.stereoRenderingPath = StereoRenderingPath.Instancing;
            UsePipeline();
            string output = Path.GetFullPath("Build");
            Directory.CreateDirectory(output);
            foreach (string path in Shaders.Concat(Interface))
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                foreach (ShaderMessage message in ShaderUtil.GetShaderMessages(shader))
                    Debug.Log($"ZETORI {message.severity} {message.file}:{message.line} {message.message}");
                if (ShaderUtil.ShaderHasError(shader)) throw new BuildFailedException($"{path} does not compile.");
            }
            AssetDatabase.ImportAsset(Compute, ImportAssetOptions.ForceUpdate);
            foreach (ShaderMessage message in ShaderUtil.GetComputeShaderMessages(AssetDatabase.LoadAssetAtPath<ComputeShader>(Compute)))
            {
                Debug.Log($"ZETORI {message.severity} {message.file}:{message.line} {message.message}");
                if (message.severity == ShaderCompilerMessageSeverity.Error) throw new BuildFailedException($"{Compute} does not compile.");
            }
            foreach ((string path, TextureImporterFormat format) in Pictures) Import(path, format);
            string[] volumes = Volumes.Select(volume => MakeVolume(volume.Path, volume.Width, volume.Height, volume.Depth, volume.Columns, volume.Squeezed)).ToArray();
            string[] assets = Shaders.Concat(Pictures.Select(picture => picture.Path)).Concat(volumes).Append(MakeLayers()).Append(Compute).ToArray();
            AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(output, new[] { Bundle(BundleName, assets), Bundle(InterfaceBundle, Interface) }, BuildAssetBundleOptions.None, BuildTarget.StandaloneWindows64);
            if (manifest == null) throw new BuildFailedException("The shader bundle was not built.");
            Debug.Log($"ZETORI built {new FileInfo(Path.Combine(output, BundleName)).Length} bytes");
        }

        private static AssetBundleBuild Bundle(string name, string[] assets) =>
            new AssetBundleBuild { assetBundleName = name, assetNames = assets, addressableNames = assets.Select(Path.GetFileNameWithoutExtension).ToArray() };

        public static void ImportPictures()
        {
            foreach ((string path, TextureImporterFormat format) in Pictures) Import(path, format);
            foreach ((string path, int width, int height, int depth, int columns, bool squeezed) in Volumes) MakeVolume(path, width, height, depth, columns, squeezed);
        }

        private static string MakeVolume(string path, int width, int height, int depth, int columns, bool squeezed)
        {
            var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            sheet.LoadImage(File.ReadAllBytes(path), false);
            int rows = (depth + columns - 1) / columns;
            if (sheet.width != width * columns || sheet.height != height * rows) throw new BuildFailedException($"{path} is {sheet.width} by {sheet.height}, not {width * columns} by {height * rows}.");
            TextureFormat format = squeezed ? TextureFormat.BC4 : TextureFormat.RGBA32;
            var volume = new Texture3D(width, height, depth, format, false) { wrapMode = squeezed ? TextureWrapMode.Clamp : TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            byte[] all = Enumerable.Range(0, depth).SelectMany(slice => Slice(sheet, slice % columns * width, slice / columns * height, width, height, format)).ToArray();
            volume.SetPixelData(all, 0);
            volume.Apply(false, true);
            string asset = "Assets/Generated/" + Path.GetFileNameWithoutExtension(path) + "Volume.asset";
            AssetDatabase.DeleteAsset(asset);
            AssetDatabase.CreateAsset(volume, asset);
            Object.DestroyImmediate(sheet);
            return asset;
        }

        public static string MakeLayers()
        {
            const string asset = "Assets/Generated/materials.asset";
            Texture2DArray layers = null;
            for (int layer = 0; layer < Layers.Length; layer++)
            {
                var picture = new Texture2D(2, 2, TextureFormat.RGBA32, true, true);
                picture.LoadImage(File.ReadAllBytes(Layers[layer]), false);
                EditorUtility.CompressTexture(picture, TextureFormat.BC7, TextureCompressionQuality.Normal);
                layers ??= new Texture2DArray(picture.width, picture.height, Layers.Length, TextureFormat.BC7, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
                for (int level = 0; level < picture.mipmapCount; level++) layers.SetPixelData(picture.GetPixelData<byte>(level), level, layer);
                Object.DestroyImmediate(picture);
            }
            layers.Apply(false, true);
            AssetDatabase.DeleteAsset(asset);
            AssetDatabase.CreateAsset(layers, asset);
            return asset;
        }

        private static byte[] Slice(Texture2D sheet, int left, int top, int width, int height, TextureFormat format)
        {
            var slice = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            var pixels = new Color32[width * height];
            Color32[] source = sheet.GetPixels32();
            for (int y = 0; y < height; y++)
                System.Array.Copy(source, (sheet.height - 1 - top - y) * sheet.width + left, pixels, y * width, width);
            slice.SetPixels32(pixels);
            slice.Apply();
            byte[] bytes;
            if (format == TextureFormat.BC4)
            {
                EditorUtility.CompressTexture(slice, format, TextureCompressionQuality.Best);
                bytes = slice.GetRawTextureData();
            }
            else bytes = pixels.SelectMany(pixel => new[] { pixel.r, pixel.g, pixel.b, pixel.a }).ToArray();
            Object.DestroyImmediate(slice);
            return bytes;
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
