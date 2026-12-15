// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Zetori.Shared.Assets
{
    internal static class BundledFonts
    {
        private const string ResourcePrefix = "Zetori.Fonts.";
        private const string SessionFolder = "Fonts";
        private const int SamplingPointSize = 90;
        private const int AtlasPadding = 9;
        private const int AtlasSize = 1024;

        private static readonly string[] FontExtensions = { ".ttf", ".otf" };
        private static readonly Dictionary<TMP_FontAsset, string> files = new Dictionary<TMP_FontAsset, string>();

        internal static string AnyFile => files.Values.First();

        internal static string? FileOf(TMP_FontAsset font) => files.TryGetValue(font, out string path) ? path : null;

        internal static TMP_FontAsset[] Load()
        {
            string userFolder = DataFolders.Fonts;
            Directory.CreateDirectory(userFolder);
            string bundledFolder = WriteBundled();
            var fonts = new List<TMP_FontAsset>();
            foreach (string path in FontFiles(bundledFolder).Concat(FontFiles(userFolder)).OrderBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase))
            {
                TMP_FontAsset? font = CreateFont(path);
                if (font == null) continue;
                fonts.Add(font);
                files[font] = path;
            }
            Log.Debug($"Loaded {fonts.Count} fonts.");
            return fonts.ToArray();
        }

        private static string WriteBundled()
        {
            foreach (string resource in EmbeddedResources.Names(ResourcePrefix))
            {
                byte[]? bytes = EmbeddedResources.Read(resource);
                if (bytes == null) continue;
                try { SessionFiles.Write(SessionFolder, resource.Substring(ResourcePrefix.Length), bytes); }
                catch (Exception e) { Log.Exception(e, $"Writing font {resource} failed"); }
            }
            return SessionFiles.Folder(SessionFolder);
        }

        private static IEnumerable<string> FontFiles(string folder) =>
            Directory.GetFiles(folder).Where(path => FontExtensions.Contains(Path.GetExtension(path).ToLowerInvariant()));

        private static TMP_FontAsset? CreateFont(string path)
        {
            try
            {
                TMP_FontAsset? font = TMP_FontAsset.CreateFontAsset(path, 0, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize);
                if (font == null)
                {
                    Log.Warning($"Font {path} could not be read.");
                    return null;
                }
                font.name = Path.GetFileNameWithoutExtension(path);
                font.hideFlags = HideFlags.DontUnloadUnusedAsset;
                UnityEngine.Object.DontDestroyOnLoad(font);
                return font;
            }
            catch (Exception e)
            {
                Log.Exception(e, $"Loading font {path} failed");
                return null;
            }
        }
    }
}
