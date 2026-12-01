// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;

namespace Zetori.Base.Remote
{
    internal static class RemoteAssembly
    {
        private const string Extension = ".dll";

        private static readonly Dictionary<string, Assembly> loaded = new Dictionary<string, Assembly>(StringComparer.Ordinal);

        internal static Assembly? Load(string name)
        {
            lock (loaded)
            {
                if (loaded.TryGetValue(name, out Assembly assembly)) return assembly;
                byte[]? bytes = RemoteAssets.Read(name + Extension);
                if (bytes == null) return null;
                assembly = Assembly.Load(bytes);
                loaded[name] = assembly;
                Log.Debug($"Loaded the remote assembly {name}.");
                return assembly;
            }
        }
    }
}
