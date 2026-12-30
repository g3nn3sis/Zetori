// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx;

namespace Zetori.Base
{
    internal static class DataFolders
    {
        internal const string DefaultConfigName = "Default";
        internal const string ConfigExtension = ".cfg";

        internal static string Root => Path.Combine(Paths.GameRootPath, PluginInfo.Name);
        internal static string Configs => Path.Combine(Root, "Configs");
        internal static string Fonts => Path.Combine(Root, "Fonts");
        internal static string Replays => Path.Combine(Root, "Replays");
        internal static string UnfinishedReplays => Path.Combine(Root, "Unfinished Replays");
        internal static string Thumbnails => Path.Combine(Root, "Thumbnails");
        internal static string ReplayExports => Path.Combine(Root, "Exported Replays");
        internal static string Webs => Path.Combine(Root, "Webs");
        internal static string CameraPaths => Path.Combine(Root, "CameraPaths");
        internal static string CameraPositions => Path.Combine(Root, "CameraPositions.txt");
        internal static string Looks => Path.Combine(Root, "Looks");
        internal static string Layouts => Path.Combine(Root, "Layouts");
        internal static string Skies => Path.Combine(Root, "Skies");
        internal static string Soundboard => Path.Combine(Root, "Soundboard");
        internal static string Tools => Path.Combine(Root, "Tools");
        internal static string DefaultConfig => Path.Combine(Configs, DefaultConfigName + ConfigExtension);
        internal static string PresetDefaults => Path.Combine(Root, "PresetDefaults.txt");
        internal static string PresetKeys => Path.Combine(Root, "PresetKeys.txt");
        internal static string TipsSeen => Path.Combine(Root, "TipsSeen.txt");
        internal static string LastVersion => Path.Combine(Root, "LastVersion.txt");
    }
}
