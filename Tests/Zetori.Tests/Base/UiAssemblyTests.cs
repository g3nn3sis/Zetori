// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using Xunit;

namespace Zetori.Tests.Base
{
    public sealed class UiAssemblyTests
    {
        private static readonly Lazy<Assembly?> Plugin = new Lazy<Assembly?>(LoadPlugin);

        [Theory]
        [InlineData("FluxUI")]
        [InlineData("FluxUI.VR")]
        public void EmbeddedLibraryHasTheIdentityThePluginReferences(string library)
        {
            Assembly? plugin = Plugin.Value;
            if (plugin == null) return;
            AssemblyName expected = plugin.GetReferencedAssemblies().Single(reference => reference.Name == library);
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".dll");
            try
            {
                using (Stream? stream = plugin.GetManifestResourceStream(library + ".dll"))
                {
                    Assert.NotNull(stream);
                    using FileStream file = File.Create(path);
                    stream.CopyTo(file);
                }
                Assert.Equal(expected.FullName, AssemblyName.GetAssemblyName(path).FullName);
            }
            finally
            {
                File.Delete(path);
            }
        }

        private static Assembly? LoadPlugin()
        {
            string? directory = typeof(UiAssemblyTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(attribute => attribute.Key == "PluginDirectory")?.Value;
            if (directory == null || !Directory.Exists(directory)) return null;
            string? newest = new DirectoryInfo(directory).GetFiles("Zetori-*.dll")
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .FirstOrDefault()?.FullName;
            return newest == null ? null : Assembly.ReflectionOnlyLoad(File.ReadAllBytes(newest));
        }
    }
}
