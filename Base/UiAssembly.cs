// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;

namespace Zetori.Base
{
    internal static class UiAssembly
    {
        private static readonly Assembly Plugin = typeof(UiAssembly).Assembly;
        private static readonly Dictionary<string, Assembly> Libraries = new Dictionary<string, Assembly>();

        private static Assembly? Resolve(object sender, ResolveEventArgs args)
        {
            if (args.RequestingAssembly != Plugin && !Libraries.ContainsValue(args.RequestingAssembly)) return null;
            return Libraries.TryGetValue(args.Name, out Assembly library) ? library : null;
        }

        internal static void Load()
        {
            if (Libraries.Count == 0) AppDomain.CurrentDomain.AssemblyResolve += Resolve;
            Load("FluxUI");
            Load("FluxUI.VR");
        }

        private static void Load(string name)
        {
            AssemblyName expected = Plugin.GetReferencedAssemblies().Single(reference => reference.Name == name);
            if (Libraries.ContainsKey(expected.FullName)) return;
            Assembly? existing = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(assembly => assembly.FullName == expected.FullName);
            if (existing == null)
            {
                byte[] bytes = EmbeddedResources.Read(name + ".dll") ?? throw new InvalidDataException($"Missing embedded {name}.dll");
                existing = Assembly.Load(bytes);
                if (existing.FullName != expected.FullName) throw new FileLoadException($"Unexpected {name} version");
            }
            Libraries.Add(expected.FullName, existing);
        }
    }
}
