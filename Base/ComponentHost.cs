// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Base
{
    internal static class ComponentHost
    {
        private static GameObject? root;
        private static bool stopped = true;

        internal static bool IsRunning => root != null && !stopped;

        internal static bool CanStart => root == null && !stopped;

        internal static int FeatureCount { get; private set; }

        internal static bool Failed { get; private set; }

        internal static void Prepare() => stopped = false;

        internal static void Start()
        {
            if (!CanStart) return;
            try
            {
                Type[] components = typeof(ObjectComponent).Assembly.GetTypes()
                    .Where(type => type.IsSubclassOf(typeof(ObjectComponent)) && !type.IsAbstract)
                    .OrderBy(ComponentOrder.Of)
                    .ThenBy(type => type.FullName, StringComparer.Ordinal)
                    .ToArray();
                root = new GameObject($"_{PluginInfo.Name}", components);
                UnityEngine.Object.DontDestroyOnLoad(root);
                FeatureCount = components.Length;
            }
            catch (Exception e)
            {
                Stop();
                Failed = true;
                Log.Exception(e, "Creating the Zetori components failed");
            }
        }

        internal static void Stop()
        {
            stopped = true;
            FeatureCount = 0;
            if (root != null) UnityEngine.Object.Destroy(root);
            root = null;
        }
    }
}
