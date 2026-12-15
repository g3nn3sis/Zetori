// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using FluxUI.Presets;

namespace Zetori.Base.Config
{
    internal static class PresetDefaults
    {
        private static readonly PresetSelection<PresetPlatform> Store = new PresetSelection<PresetPlatform>(
            DataFolders.PresetDefaults, error => Log.Exception(error, "Accessing preset defaults failed"));

        internal static string? Get(PresetPlatform platform) => Store.Get(platform);

        internal static void Set(PresetPlatform platform, string? name) => Store.Set(platform, name);

        internal static void Renamed(string name, string newName) => Store.Renamed(name, newName);

        internal static void Removed(string name) => Store.Removed(name);
    }
}
