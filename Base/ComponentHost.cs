// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using UnityEngine;
using Zetori.Functions;
using Zetori.Shared;

namespace Zetori.Base
{
    internal static class ComponentHost
    {
        private static readonly Dictionary<Type, Component> running = new Dictionary<Type, Component>();
        private static Type[] components = Array.Empty<Type>();
        private static GameObject? root;
        private static bool stopped = true;

        internal static bool IsRunning => root != null && !stopped;

        internal static bool CanStart => root == null && !stopped;

        internal static int FeatureCount => running.Count;

        internal static bool Failed { get; private set; }

        internal static void Prepare() => stopped = false;

        internal static void Start()
        {
            if (!CanStart) return;
            try
            {
                components = typeof(ObjectComponent).Assembly.GetTypes()
                    .Where(type => type.IsSubclassOf(typeof(ObjectComponent)) && !type.IsAbstract)
                    .OrderBy(ComponentOrder.Of)
                    .ThenBy(type => type.FullName, StringComparer.Ordinal)
                    .ToArray();
                Stopwatch total = StartupTiming.Begin();
                root = new GameObject($"_{PluginInfo.Name}");
                foreach (Type component in components)
                    if (FunctionComponents.Wanted(component)) Add(root, component);
                UnityEngine.Object.DontDestroyOnLoad(root);
                StartupTiming.Report($"starting {running.Count} features", total);
            }
            catch (Exception e)
            {
                Stop();
                Failed = true;
                Log.Exception(e, "Creating the Zetori components failed");
            }
        }

        internal static void Sync()
        {
            if (root == null || stopped) return;
            foreach (Type component in components)
            {
                bool wanted = FunctionComponents.Wanted(component);
                if (wanted == running.ContainsKey(component)) continue;
                try
                {
                    if (wanted) Add(root, component);
                    else Remove(component);
                }
                catch (Exception e) { Log.Exception(e, $"{(wanted ? "Loading" : "Unloading")} {component.Name} failed"); }
            }
        }

        private static void Add(GameObject host, Type component)
        {
            Stopwatch watch = StartupTiming.Begin();
            running[component] = host.AddComponent(component);
            StartupTiming.Report(component.Name, watch);
        }

        private static void Remove(Type component)
        {
            Component instance = running[component];
            running.Remove(component);
            if (instance != null) UnityEngine.Object.Destroy(instance);
        }

        internal static void Stop()
        {
            stopped = true;
            running.Clear();
            if (root != null) UnityEngine.Object.Destroy(root);
            root = null;
        }
    }
}
