// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Sections.Controls
{
    internal sealed class PresetList<T>
    {
        private const string Custom = "Custom";

        private readonly string[] labels;
        private readonly string[] withCustom;
        private readonly T[] values;

        internal PresetList(params (string Label, T Value)[] presets)
        {
            labels = Array.ConvertAll(presets, preset => preset.Label);
            values = Array.ConvertAll(presets, preset => preset.Value);
            withCustom = new string[presets.Length + 1];
            labels.CopyTo(withCustom, 0);
            withCustom[presets.Length] = Custom;
        }

        internal IReadOnlyList<string> Labels(T current) => Find(current) < 0 ? withCustom : labels;

        internal int IndexOf(T current)
        {
            int index = Find(current);
            return index < 0 ? values.Length : index;
        }

        internal T Pick(int index, T current) => index >= 0 && index < values.Length ? values[index] : current;

        private int Find(T value)
        {
            for (int i = 0; i < values.Length; i++)
                if (EqualityComparer<T>.Default.Equals(values[i], value)) return i;
            return -1;
        }
    }
}
