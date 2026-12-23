// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Networking;
using Zetori.Base;

namespace Zetori.Sky.Rendering
{
    internal sealed class SkyTexture : IDisposable
    {
        private const string Folder = "Skies";
        private const string ResourcePrefix = "Zetori.Skies.";

        private UnityWebRequest? request;

        internal SkyTexture(SkyEntry entry)
        {
            Entry = entry;
            string path = entry.Source;
            if (entry.Embedded)
            {
                byte[] image = EmbeddedResources.Read(ResourcePrefix + entry.Source) ?? throw new FileNotFoundException("The sky is missing from the plugin.", entry.Source);
                path = SessionFiles.Write(Folder, entry.Source, image);
            }
            request = UnityWebRequestTexture.GetTexture(new Uri(path).AbsoluteUri, true);
            request.SendWebRequest();
        }

        internal static bool Exists(SkyEntry entry) => entry.Embedded ? EmbeddedResources.Names(ResourcePrefix + entry.Source).Any() : File.Exists(entry.Source);

        internal SkyEntry Entry { get; }

        internal Texture2D? Texture { get; private set; }

        internal bool Failed { get; private set; }

        internal bool Ready
        {
            get
            {
                if (request == null) return Texture != null;
                if (!request.isDone) return false;
                Finish(request);
                return Texture != null;
            }
        }

        private void Finish(UnityWebRequest finished)
        {
            request = null;
            using (finished)
            {
                if (finished.result != UnityWebRequest.Result.Success)
                {
                    Failed = true;
                    Log.Error($"Loading the sky '{Entry.Name}' failed: {finished.error}");
                    return;
                }
                Texture = DownloadHandlerTexture.GetContent(finished);
            }
            Texture.name = $"_Zetori Sky {Entry.Name}";
            Texture.wrapModeU = TextureWrapMode.Repeat;
            Texture.wrapModeV = TextureWrapMode.Clamp;
            Texture.filterMode = FilterMode.Bilinear;
            Texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
        }

        public void Dispose()
        {
            request?.Dispose();
            request = null;
            if (Texture != null) UnityEngine.Object.Destroy(Texture);
            Texture = null;
        }
    }
}
