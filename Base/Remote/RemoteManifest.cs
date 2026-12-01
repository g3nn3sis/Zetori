// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;

namespace Zetori.Base.Remote
{
    internal static class RemoteManifest
    {
        private const string ResourceName = "Zetori.Remote.manifest";
        private const int FieldCount = 3;

        private static RemoteAsset[]? assets;

        internal static IReadOnlyList<RemoteAsset> Assets => assets ??= Parse();

        private static RemoteAsset[] Parse()
        {
            byte[]? bytes = EmbeddedResources.Read(ResourceName);
            if (bytes == null)
            {
                Log.Error($"The embedded {ResourceName} is missing; no remote assets can load.");
                return Array.Empty<RemoteAsset>();
            }
            var parsed = new List<RemoteAsset>();
            foreach (string line in Encoding.UTF8.GetString(bytes).Split('\n'))
            {
                string[] fields = line.Trim().Split(' ');
                if (fields.Length != FieldCount || !long.TryParse(fields[2], out long length)) continue;
                parsed.Add(new RemoteAsset(fields[0], fields[1], length));
            }
            return parsed.ToArray();
        }
    }
}
