// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;

namespace Zetori.UI.Desktop.Workspace
{
    internal static class NumericText
    {
        internal static string Format<T>(T value) where T : struct, IFormattable =>
            value.ToString(typeof(T) == typeof(float) ? "R" : null, CultureInfo.InvariantCulture);

        internal static float ParseSlider(string text, float previous, float min, float max)
        {
            bool parsed = float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float typed)
                || float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out typed);
            return parsed && !float.IsNaN(typed) && !float.IsInfinity(typed)
                ? Math.Min(max, Math.Max(min, typed)) : previous;
        }
    }
}
