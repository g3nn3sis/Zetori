// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;

namespace Zetori.Shared.Assets
{
    internal static class FontChoices
    {
        private static readonly Dictionary<ConfigEntry<int>, ConfigEntry<string>> names = new Dictionary<ConfigEntry<int>, ConfigEntry<string>>();
        private static int suspended;

        private static bool Active => suspended == 0 && AssetManager.discoveredFonts.Length > 0;

        internal static void Register(ConfigEntry<int> index, ConfigEntry<string> name)
        {
            names[index] = name;
            index.SettingChanged += (_, _) => Remember(index);
        }

        internal static IDisposable Suspend() => new Suspension();

        internal static void Copy(ConfigEntry<int> source, ConfigEntry<int> target)
        {
            target.Value = source.Value;
            names[target].Value = names[source].Value;
        }

        internal static void Resolve()
        {
            if (AssetManager.discoveredFonts.Length == 0) return;
            foreach (KeyValuePair<ConfigEntry<int>, ConfigEntry<string>> pair in names)
            {
                int found = IndexOf(pair.Value.Value);
                if (found >= 0) pair.Key.Value = found;
                else if (pair.Value.Value.Length == 0) Remember(pair.Key);
            }
        }

        private static void Remember(ConfigEntry<int> index)
        {
            if (!Active) return;
            names[index].Value = NameAt(index.Value);
        }

        private static string NameAt(int index) =>
            AssetManager.discoveredFonts[Mathf.Clamp(index, 0, AssetManager.discoveredFonts.Length - 1)].name;

        private static int IndexOf(string name)
        {
            if (name.Length == 0) return -1;
            TMPro.TMP_FontAsset[] fonts = AssetManager.discoveredFonts;
            for (int i = 0; i < fonts.Length; i++)
                if (string.Equals(fonts[i].name, name, StringComparison.Ordinal)) return i;
            return -1;
        }

        private sealed class Suspension : IDisposable
        {
            internal Suspension() => suspended++;

            public void Dispose() => suspended--;
        }
    }
}
