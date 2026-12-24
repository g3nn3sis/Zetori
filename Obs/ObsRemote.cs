// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared;

namespace Zetori.Obs
{
    internal static class ObsRemote
    {
        internal static bool Allows(ObsEndpoint endpoint, string confirmed) =>
            endpoint.IsLoopback || string.Equals(confirmed, endpoint.ToString(), StringComparison.OrdinalIgnoreCase);

        internal static string Load(string path) => File.Exists(path) ? File.ReadAllText(path).Trim() : string.Empty;

        internal static void Save(string path, ObsEndpoint endpoint)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            AtomicFile.WriteAllText(path, endpoint.ToString());
        }
    }
}
