// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using FluxUI.Presets;

namespace Zetori.Base.Config
{
    internal static class PresetCatalog
    {
        internal static PresetStore At(string folder) => new PresetStore(folder, DataFolders.ConfigExtension, DataFolders.DefaultConfigName);

        internal static IEnumerable<string> ConfigFiles(string folder) => At(folder).ConfigFiles();

        internal static bool IsPreset(string name) => PresetStore.IsAllowed(name, DataFolders.DefaultConfigName);

        internal static string[] Names(string folder) => At(folder).Names();

        internal static string? Step(string[] names, string? current, int step) => PresetStore.Step(names, current, step);
    }
}
