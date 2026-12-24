// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;

namespace Zetori.UI.Panels
{
    internal sealed class NumberFields
    {
        private const int MaximumLength = 16;

        private readonly Dictionary<string, (string Source, string Text)> fields = new Dictionary<string, (string, string)>();

        internal void Draw(IPanelSurface panel, string label, float value)
        {
            string source = value.ToString("0.###", CultureInfo.InvariantCulture);
            if (!fields.TryGetValue(label, out (string Source, string Text) field) || field.Source != source) field = (source, source);
            using (panel.Row())
            {
                panel.Label(label);
                field.Text = panel.TextField(field.Text, MaximumLength);
            }
            fields[label] = field;
        }

        internal float Read(string label, float fallback)
        {
            if (!fields.TryGetValue(label, out (string Source, string Text) field) || field.Text == field.Source) return fallback;
            bool parsed = float.TryParse(field.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float value);
            return parsed && !float.IsNaN(value) && !float.IsInfinity(value) ? value : fallback;
        }

        internal void Reset() => fields.Clear();
    }
}
