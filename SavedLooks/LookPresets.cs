// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Shared;
using Zetori.UI.Toasts;

namespace Zetori.SavedLooks
{
    internal static class LookPresets
    {
        private static readonly PresetStore Store = new PresetStore(DataFolders.Looks, DataFolders.ConfigExtension, string.Empty);
        private static readonly DiskChangeCheck folder = new DiskChangeCheck(() => DataFolders.Looks);

        private static string[] names = Array.Empty<string>();
        private static bool listDirty = true;

        internal static string[] Names
        {
            get
            {
                if (!folder.Changed() && !listDirty) return names;
                listDirty = false;
                try { names = Store.Names(); }
                catch (Exception e) { Log.Exception(e, "Listing saved looks failed"); }
                return names;
            }
        }

        internal static bool IsAllowed(string name) => Store.IsPreset(name);

        internal static bool Save(string name) =>
            Attempt(() => Store.Save(name, CasterConfig.SaveLookSnapshot()), $"Look saved: {name}", $"Could not save look {name}");

        internal static bool Load(string name) =>
            Attempt(() => CasterConfig.ApplyLook(Store.Read(name)), $"Look loaded: {name}", $"Could not load look {name}");

        internal static bool Delete(string name) =>
            Attempt(() => Store.Delete(name), $"Look deleted: {name}", $"Could not delete look {name}");

        internal static bool Rename(string name, string newName) =>
            Attempt(() =>
            {
                if (!Store.Rename(name, newName)) throw new IOException($"'{name}' is gone or '{newName}' already exists.");
            }, $"Look renamed: {newName}", $"Could not rename look {name}");

        private static bool Attempt(Action change, string done, string failed)
        {
            listDirty = true;
            try { change(); }
            catch (Exception e)
            {
                Log.Exception(e, failed);
                Toast.Show(ToastTopic.Presets, failed, ToastKind.Warning);
                return false;
            }
            Log.Info($"{done}.");
            Toast.Show(ToastTopic.Presets, done, ToastKind.Success);
            return true;
        }
    }
}
